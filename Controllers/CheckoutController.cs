using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class CheckoutController(AppDbContext dbContext, ILogger<CheckoutController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await BuildViewModelAsync(new CheckoutViewModel(), cancellationToken);
        if (model.Lines.Count == 0)
        {
            TempData["ErrorMessage"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }
        if (model.Addresses.Count > 0) model.AddressId = model.Addresses.FirstOrDefault(address => address.IsDefault)?.AddressId ?? model.Addresses[0].AddressId;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (!ModelState.IsValid)
        {
            await RebuildViewModelAsync(model, cancellationToken);
            return View("Index", model);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var cart = await dbContext.Carts
                .Include(item => item.CartItems)
                .ThenInclude(item => item.Product)
                .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
            if (cart is null || cart.CartItems.Count == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            Address address;
            if (model.AddNewAddress)
            {
                address = new Address
                {
                    UserId = userId,
                    City = model.City.Trim(),
                    SubCity = model.SubCity.Trim(),
                    SpecificAddress = model.SpecificAddress.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    IsDefault = false
                };
                dbContext.Addresses.Add(address);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            else
            {
                address = await dbContext.Addresses.SingleOrDefaultAsync(
                    item => item.AddressId == model.AddressId && item.UserId == userId, cancellationToken)
                    ?? null!;
                if (address is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    ModelState.AddModelError(nameof(model.AddressId), "Select one of your saved delivery addresses.");
                    await RebuildViewModelAsync(model, cancellationToken);
                    return View("Index", model);
                }
            }

            decimal total = 0m;
            var orderItems = new List<OrderItem>(cart.CartItems.Count);
            foreach (var cartItem in cart.CartItems)
            {
                var product = cartItem.Product;
                if (product is null || !product.IsAvailable || cartItem.Quantity < 1 || cartItem.Quantity > product.StockQuantity)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    TempData["ErrorMessage"] = "Stock changed while you were checking out. Review your cart and try again.";
                    return RedirectToAction("Index", "Cart");
                }

                var stockRows = await dbContext.Products
                    .Where(item => item.ProductId == product.ProductId && item.IsAvailable && item.StockQuantity >= cartItem.Quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.StockQuantity, item => item.StockQuantity - cartItem.Quantity), cancellationToken);
                if (stockRows != 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    TempData["ErrorMessage"] = "Stock changed while you were checking out. Review your cart and try again.";
                    return RedirectToAction("Index", "Cart");
                }

                var subtotal = decimal.Round(product.Price * cartItem.Quantity, 2, MidpointRounding.AwayFromZero);
                total += subtotal;
                orderItems.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Quantity = cartItem.Quantity,
                    UnitPrice = product.Price,
                    SubTotal = subtotal
                });
            }

            var order = new Order
            {
                UserId = userId,
                AddressId = address.AddressId,
                DeliveryCity = address.City,
                DeliverySubCity = address.SubCity,
                DeliverySpecificAddress = address.SpecificAddress,
                DeliveryPhoneNumber = address.PhoneNumber,
                OrderDate = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Status = "Pending",
                TotalAmount = total,
                OrderItems = orderItems,
                Payment = new Payment
                {
                    PaymentMethod = model.PaymentMethod,
                    PaymentStatus = "Pending",
                    Amount = total
                }
            };
            dbContext.Orders.Add(order);
            dbContext.CartItems.RemoveRange(cart.CartItems);
            cart.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = $"Order #{order.OrderId} has been placed.";
            return RedirectToAction("Details", "Orders", new { id = order.OrderId });
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure
                                                  || exception.SqlState == PostgresErrorCodes.DeadlockDetected)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogInformation(exception, "Checkout transaction could not be serialized for customer {UserId}.", userId);
            TempData["ErrorMessage"] = "Inventory changed while checking out. Please review your cart and try again.";
            return RedirectToAction("Index", "Cart");
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogError(exception, "Checkout save failed for customer {UserId}.", userId);
            TempData["ErrorMessage"] = "We couldn’t place your order. Please review your cart and try again.";
            return RedirectToAction("Index", "Cart");
        }
    }

    private async Task<CheckoutViewModel> BuildViewModelAsync(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        model.Addresses = await dbContext.Addresses.AsNoTracking()
            .Where(address => address.UserId == userId)
            .OrderByDescending(address => address.IsDefault)
            .ThenBy(address => address.AddressId)
            .Select(address => new AddressRowViewModel(address.AddressId, address.City, address.SubCity,
                address.SpecificAddress, address.PhoneNumber, address.IsDefault))
            .ToListAsync(cancellationToken);
        model.Lines = await dbContext.CartItems.AsNoTracking()
            .Where(item => item.Cart!.UserId == userId)
            .Select(item => new CartLineViewModel(item.CartItemId, item.ProductId, item.Product!.Name,
                item.Product.ImageUrl, item.Product.Price, item.Quantity, item.Product.StockQuantity, item.Product.IsAvailable))
            .ToListAsync(cancellationToken);
        model.Total = model.Lines.Sum(line => line.Subtotal);
        return model;
    }

    private async Task RebuildViewModelAsync(CheckoutViewModel model, CancellationToken cancellationToken) =>
        await BuildViewModelAsync(model, cancellationToken);

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
