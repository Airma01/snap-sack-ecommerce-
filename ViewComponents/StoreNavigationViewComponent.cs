using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.ViewComponents;

public sealed class StoreNavigationViewComponent(AppDbContext dbContext) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new CategoryOptionViewModel(category.CategoryId, category.Name))
            .Take(8)
            .ToListAsync(cancellationToken);

        var principal = HttpContext.User;
        var isCustomer = principal.IsInRole("Customer");
        var isAdmin = principal.IsInRole("Admin");
        var cartCount = 0;
        var wishlistCount = 0;
        if (isCustomer && int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            cartCount = await dbContext.CartItems.AsNoTracking()
                .Where(item => item.Cart!.UserId == userId)
                .SumAsync(item => (int?)item.Quantity, cancellationToken) ?? 0;
            wishlistCount = await dbContext.WishlistItems.AsNoTracking()
                .CountAsync(item => item.UserId == userId, cancellationToken);
        }

        return View(new StoreNavigationViewModel
        {
            CustomerName = principal.FindFirstValue(ClaimTypes.Name),
            IsCustomer = isCustomer,
            IsAdmin = isAdmin,
            CartCount = cartCount,
            WishlistCount = wishlistCount,
            Categories = categories
        });
    }
}
