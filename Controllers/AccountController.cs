using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Controllers;

public sealed class AccountController(
    IAccountService accountService,
    ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? RedirectToRoleHome()
        : View(new RegisterViewModel());

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await accountService.RegisterCustomerAsync(model, cancellationToken);
            if (result == RegistrationResult.DuplicateEmail)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Customer registration failed.");
            ModelState.AddModelError(string.Empty, "We couldn’t complete registration right now. Please try again shortly.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Your account is ready. Sign in to continue.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToRoleHome();
        }

        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpGet("/Admin/Login")]
    public IActionResult AdminLogin(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.IsInRole("Admin")
                ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
                : RedirectToAction(nameof(AccessDenied));
        }

        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) && returnUrl!.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
            ? returnUrl
            : "/Admin/Dashboard";
        return View("AdminLogin", new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Login(LoginViewModel model, string? returnUrl, CancellationToken cancellationToken) =>
        SignInAsync(model, returnUrl, adminOnly: false, cancellationToken);

    [AllowAnonymous]
    [HttpPost("/Admin/Login")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdminLogin(LoginViewModel model, string? returnUrl, CancellationToken cancellationToken) =>
        SignInAsync(model, returnUrl, adminOnly: true, cancellationToken);

    private async Task<IActionResult> SignInAsync(
        LoginViewModel model,
        string? returnUrl,
        bool adminOnly,
        CancellationToken cancellationToken)
    {
        var safeAdminReturnUrl = Url.IsLocalUrl(returnUrl)
            && returnUrl!.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
                ? returnUrl
                : "/Admin/Dashboard";
        ViewData["ReturnUrl"] = adminOnly
            ? safeAdminReturnUrl
            : Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        if (!ModelState.IsValid)
        {
            return adminOnly ? View("AdminLogin", model) : View("Login", model);
        }

        try
        {
            var user = await accountService.AuthenticateAsync(model.Email, model.Password, cancellationToken);
            if (user is null)
            {
                ModelState.AddModelError(string.Empty, "The email or password you entered is incorrect.");
                return adminOnly ? View("AdminLogin", model) : View("Login", model);
            }

            if (adminOnly && user.Role != "Admin")
            {
                ModelState.AddModelError(string.Empty, "This sign-in page is for administrator accounts.");
                return View("AdminLogin", model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(ClaimTypes.Role, user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var properties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                AllowRefresh = true,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
            if (adminOnly || Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(adminOnly ? safeAdminReturnUrl : returnUrl!);
            }

            return RedirectToRoleHome(user.Role);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Sign-in failed.");
            ModelState.AddModelError(string.Empty, "We couldn’t sign you in right now. Please try again shortly.");
            return adminOnly ? View("AdminLogin", model) : View("Login", model);
        }
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = "Customer")]
    [HttpGet]
    public IActionResult MyAccount() => RedirectToAction("Index", "Customer");

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult RedirectToRoleHome(string? role = null)
    {
        role ??= User.FindFirstValue(ClaimTypes.Role);
        return role switch
        {
            "Admin" => RedirectToAction("Index", "Dashboard", new { area = "Admin" }),
            "Customer" => RedirectToAction("Index", "Customer"),
            _ => RedirectToAction("Index", "Home")
        };
    }
}
