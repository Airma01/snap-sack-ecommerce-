using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;

namespace snap_sack_ecommerce_.Services;

public static class InitialAdminInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var email = configuration["InitialAdmin:Email"]?.Trim();
        var password = configuration["InitialAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Configure both InitialAdmin:Email and InitialAdmin:Password, or configure neither.");
        }

        if (!new EmailAddressAttribute().IsValid(email))
        {
            throw new InvalidOperationException("InitialAdmin:Email must be a valid email address.");
        }

        if (password.Length < 16)
        {
            throw new InvalidOperationException("The initial Admin password must be at least 16 characters.");
        }

        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var normalizedEmail = email.ToLowerInvariant();
        if (await dbContext.ApplicationUsers.AnyAsync(user => user.Email.ToLower() == normalizedEmail))
        {
            return;
        }

        var user = new ApplicationUser
        {
            FirstName = configuration["InitialAdmin:FirstName"]?.Trim() is { Length: > 0 } firstName ? firstName : "SnapSack",
            LastName = configuration["InitialAdmin:LastName"]?.Trim() is { Length: > 0 } lastName ? lastName : "Admin",
            Email = normalizedEmail,
            PhoneNumber = configuration["InitialAdmin:PhoneNumber"]?.Trim() ?? string.Empty,
            Role = "Admin",
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<ApplicationUser>>()
            .HashPassword(user, password);
        dbContext.ApplicationUsers.Add(user);
        await dbContext.SaveChangesAsync();
    }
}
