using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class CartController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var rows = await dbContext.CartItems.AsNoTracking()
            .Where(item => item.Cart!.UserId == userId)
            .OrderBy(item => item.AddedAt)
            .Select(item => new CartLineViewModel(
                item.CartItemId,
                item.ProductId,
                item.Product!.Name,
                item.Product.ImageUrl,
                item.Product.Price,
                item.Quantity,
                item.Product.StockQuantity,
                item.Product.IsAvailable))
            .ToListAsync(cancellationToken);
        return View(new CartPageViewModel { Lines = rows, Total = rows.Sum(item => item.Subtotal) });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        var safeReturnUrl = SafeReturnUrl(returnUrl);
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = safeReturnUrl });
        }
        if (!User.IsInRole("Customer")) return Forbid();
        if (quantity < 1 || quantity > 100)
        {
            TempData["ErrorMessage"] = "Choose a quantity between 1 and 100.";
            return LocalRedirect(safeReturnUrl);
        }

        var userId = GetUserId();
        var product = await dbContext.Products.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ProductId == productId && item.IsAvailable, cancellationToken);
        if (product is null || product.StockQuantity < 1)
        {
            TempData["ErrorMessage"] = "This product is currently unavailable.";
            return LocalRedirect(safeReturnUrl);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var cart = await dbContext.Carts.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart { UserId = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var cartItem = await dbContext.CartItems.SingleOrDefaultAsync(
            item => item.CartId == cart.CartId && item.ProductId == productId, cancellationToken);
        var nextQuantity = (cartItem?.Quantity ?? 0) + quantity;
        if (nextQuantity > product.StockQuantity)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["ErrorMessage"] = $"Only {product.StockQuantity} units are available.";
            return LocalRedirect(safeReturnUrl);
        }

        if (cartItem is null)
        {
            dbContext.CartItems.Add(new CartItem
            {
                CartId = cart.CartId,
                ProductId = productId,
                Quantity = quantity,
                AddedAt = DateTime.UtcNow
            });
        }
        else
        {
            cartItem.Quantity = nextQuantity;
            cartItem.AddedAt ??= DateTime.UtcNow;
        }
        cart.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["SuccessMessage"] = "Added to your cart.";
        return LocalRedirect(safeReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, CartQuantityViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Index));
        var userId = GetUserId();
        var line = await dbContext.CartItems
            .Include(item => item.Cart)
            .Include(item => item.Product)
            .SingleOrDefaultAsync(item => item.Cart!.UserId == userId && item.CartItemId == id, cancellationToken);
        if (line is null) return NotFound();
        if (line.Product is null || !line.Product.IsAvailable || model.Quantity > line.Product.StockQuantity)
        {
            TempData["ErrorMessage"] = "The requested quantity is no longer available.";
            return RedirectToAction(nameof(Index));
        }
        line.Quantity = model.Quantity;
        line.Cart!.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Cart updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var line = await dbContext.CartItems
            .Include(item => item.Cart)
            .SingleOrDefaultAsync(item => item.Cart!.UserId == userId && item.CartItemId == id, cancellationToken);
        if (line is null) return NotFound();
        dbContext.CartItems.Remove(line);
        if (line.Cart is not null) line.Cart.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Item removed from your cart.";
        return RedirectToAction(nameof(Index));
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string SafeReturnUrl(string? returnUrl) => Url.IsLocalUrl(returnUrl)
        ? returnUrl!
        : Url.Action("Products", "Catalog")!;
}
