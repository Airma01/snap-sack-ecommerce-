using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.ViewModels;

namespace snap_sack_ecommerce_.Services;

public enum RegistrationResult
{
    Created,
    DuplicateEmail
}

public interface IAccountService
{
    Task<RegistrationResult> RegisterCustomerAsync(RegisterViewModel model, CancellationToken cancellationToken = default);
    Task<ApplicationUser?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<ApplicationUser?> FindByIdAsync(int userId, CancellationToken cancellationToken = default);
}

public sealed class AccountService(
    AppDbContext dbContext,
    IPasswordHasher<ApplicationUser> passwordHasher) : IAccountService
{
    public async Task<RegistrationResult> RegisterCustomerAsync(
        RegisterViewModel model,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(model.Email);
        var alreadyExists = await dbContext.ApplicationUsers
            .AnyAsync(user => user.Email.ToLower() == email, cancellationToken);
        if (alreadyExists)
        {
            return RegistrationResult.DuplicateEmail;
        }

        var user = new ApplicationUser
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = email,
            PhoneNumber = model.PhoneNumber.Trim(),
            Role = "Customer",
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, model.Password);
        dbContext.ApplicationUsers.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return RegistrationResult.Created;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            return RegistrationResult.DuplicateEmail;
        }
    }

    public async Task<ApplicationUser?> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await dbContext.ApplicationUsers
            .SingleOrDefaultAsync(candidate => candidate.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null || user.Role is not ("Admin" or "Customer") || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return null;
        }

        PasswordVerificationResult verificationResult;
        try
        {
            verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        }
        catch (FormatException)
        {
            return null;
        }

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return user;
    }

    public Task<ApplicationUser?> FindByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        dbContext.ApplicationUsers.AsNoTracking()
            .SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
