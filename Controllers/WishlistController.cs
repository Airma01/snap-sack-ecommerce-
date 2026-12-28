using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class WishlistController(AppDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var savedItems = await dbContext.WishlistItems.AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.AddedAt)
            .Select(item => new { item.WishlistItemId, item.ProductId })
            .ToListAsync(cancellationToken);
        var productIds = savedItems.Select(item => item.ProductId).ToArray();
        IReadOnlyList<StoreProductCard> cards = productIds.Length == 0 ? Array.Empty<StoreProductCard>()
            : await StorefrontProductQueries.ToCardsAsync(dbContext,
                dbContext.Products.AsNoTracking().Where(product => productIds.Contains(product.ProductId)), cancellationToken);
        var cardLookup = cards.ToDictionary(product => product.ProductId);
        var products = savedItems.Where(item => cardLookup.ContainsKey(item.ProductId))
            .Select(item => new WishlistProductRowViewModel(item.WishlistItemId, cardLookup[item.ProductId]))
            .ToArray();
        return View(new WishlistPageViewModel { Products = products });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var destination = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Products", "Catalog")!;
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account", new { returnUrl = destination });
        if (!User.IsInRole("Customer")) return Forbid();

        var userId = GetUserId();
        var productExists = await dbContext.Products.AsNoTracking()
            .AnyAsync(product => product.ProductId == productId && product.IsAvailable, cancellationToken);
        if (!productExists)
        {
            TempData["ErrorMessage"] = "This product is currently unavailable.";
            return LocalRedirect(destination);
        }
        if (!await dbContext.WishlistItems.AnyAsync(item => item.UserId == userId && item.ProductId == productId, cancellationToken))
        {
            dbContext.WishlistItems.Add(new WishlistItem { UserId = userId, ProductId = productId, AddedAt = DateTime.UtcNow });
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                dbContext.ChangeTracker.Clear();
                if (!await dbContext.WishlistItems.AnyAsync(item => item.UserId == userId && item.ProductId == productId, cancellationToken))
                    throw;
            }
        }
        TempData["SuccessMessage"] = "Saved to your wishlist.";
        return LocalRedirect(destination);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var item = await dbContext.WishlistItems.SingleOrDefaultAsync(
            wishlistItem => wishlistItem.WishlistItemId == id && wishlistItem.UserId == userId, cancellationToken);
        if (item is null) return NotFound();
        dbContext.WishlistItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Removed from your wishlist.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveToCart(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var wishlistItem = await dbContext.WishlistItems
            .Include(item => item.Product)
            .SingleOrDefaultAsync(item => item.WishlistItemId == id && item.UserId == userId, cancellationToken);
        if (wishlistItem?.Product is null) return NotFound();
        if (!wishlistItem.Product.IsAvailable || wishlistItem.Product.StockQuantity < 1)
        {
            TempData["ErrorMessage"] = "This product is currently unavailable.";
            return RedirectToAction(nameof(Index));
        }

        var cart = await dbContext.Carts.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart { UserId = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        var cartItem = await dbContext.CartItems.FirstOrDefaultAsync(
            item => item.CartId == cart.CartId && item.ProductId == wishlistItem.ProductId, cancellationToken);
        if (cartItem is null)
        {
            dbContext.CartItems.Add(new CartItem
            {
                CartId = cart.CartId,
                ProductId = wishlistItem.ProductId,
                Quantity = 1,
                AddedAt = DateTime.UtcNow
            });
        }
        else if (cartItem.Quantity < wishlistItem.Product.StockQuantity)
        {
            cartItem.Quantity++;
        }
        else
        {
            TempData["ErrorMessage"] = "Your cart already contains all available stock for this item.";
            return RedirectToAction(nameof(Index));
        }

        dbContext.WishlistItems.Remove(wishlistItem);
        cart.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["SuccessMessage"] = "Moved to your cart.";
        return RedirectToAction("Index", "Cart");
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
