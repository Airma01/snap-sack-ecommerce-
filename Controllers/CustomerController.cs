using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

[Authorize(Roles = "Customer")]
public sealed class CustomerController(
    AppDbContext dbContext,
    IPasswordHasher<ApplicationUser> passwordHasher) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var profile = await dbContext.ApplicationUsers.AsNoTracking()
            .Where(user => user.UserId == userId && user.Role == "Customer")
            .Select(user => new { user.FirstName, user.LastName, user.Email, user.PhoneNumber })
            .SingleOrDefaultAsync(cancellationToken);
        if (profile is null) return Forbid();
        var orderCount = await dbContext.Orders.AsNoTracking().CountAsync(order => order.UserId == userId, cancellationToken);
        var wishlistCount = await dbContext.WishlistItems.AsNoTracking().CountAsync(item => item.UserId == userId, cancellationToken);
        var cartCount = await dbContext.CartItems.AsNoTracking()
            .Where(item => item.Cart!.UserId == userId)
            .SumAsync(item => (int?)item.Quantity, cancellationToken) ?? 0;
        var recentOrders = await dbContext.Orders.AsNoTracking()
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.OrderDate)
            .Take(5)
            .Select(order => new CustomerOrderRowViewModel(order.OrderId, order.OrderDate, order.TotalAmount,
                order.Status, order.Payment == null ? "Unpaid" : order.Payment.PaymentStatus))
            .ToListAsync(cancellationToken);
        var reviewableProducts = await dbContext.OrderItems.AsNoTracking()
            .Where(item => item.Order!.UserId == userId
                && item.Order.Status.ToLower() == "delivered"
                && item.Order.Payment != null
                && item.Order.Payment.PaymentStatus.ToLower() == "paid"
                && !dbContext.Reviews.Any(review => review.UserId == userId && review.ProductId == item.ProductId))
            .GroupBy(item => new { item.ProductId, item.Product!.Name, item.Product.ImageUrl })
            .Select(group => new CustomerReviewCandidateViewModel(group.Key.ProductId, group.Key.Name,
                group.Key.ImageUrl, group.Max(item => item.Order!.OrderDate)))
            .OrderByDescending(item => item.PurchasedAt)
            .Take(6)
            .ToListAsync(cancellationToken);
        return View(new CustomerDashboardViewModel
        {
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Email = profile.Email,
            PhoneNumber = profile.PhoneNumber,
            OrderCount = orderCount,
            WishlistCount = wishlistCount,
            CartCount = cartCount,
            RecentOrders = recentOrders,
            ReviewableProducts = reviewableProducts
        });
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile(CancellationToken cancellationToken)
    {
        var profile = await dbContext.ApplicationUsers.AsNoTracking()
            .Where(user => user.UserId == GetUserId() && user.Role == "Customer")
            .Select(user => new ProfileFormViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber
            })
            .SingleOrDefaultAsync(cancellationToken);
        return profile is null ? Forbid() : View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(ProfileFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await dbContext.ApplicationUsers.SingleOrDefaultAsync(
            item => item.UserId == GetUserId() && item.Role == "Customer", cancellationToken);
        if (user is null) return Forbid();
        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        var authTicket = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (authTicket.Succeeded && authTicket.Principal is not null)
        {
            var refreshedClaims = authTicket.Principal.Claims
                .Where(claim => claim.Type != ClaimTypes.Name)
                .Append(new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"));
            var refreshedIdentity = new ClaimsIdentity(refreshedClaims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(refreshedIdentity), authTicket.Properties);
        }
        TempData["SuccessMessage"] = "Your profile has been updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await dbContext.ApplicationUsers.SingleOrDefaultAsync(
            item => item.UserId == GetUserId() && item.Role == "Customer", cancellationToken);
        if (user is null) return Forbid();
        var check = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword);
        if (check == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "The current password is incorrect.");
            return View(model);
        }
        user.PasswordHash = passwordHasher.HashPassword(user, model.NewPassword);
        await dbContext.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "Your password has been changed.";
        return RedirectToAction(nameof(Index));
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
