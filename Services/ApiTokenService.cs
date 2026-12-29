using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using snap_sack_ecommerce_.Models;
namespace snap_sack_ecommerce_.Services;
public sealed class ApiTokenService(IConfiguration configuration)
{
    private string Secret => configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
    public (string Token, DateTime Expires) CreateAccessToken(ApplicationUser user)
    {
        var expires = DateTime.UtcNow.AddMinutes(15);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier,user.UserId.ToString()), new Claim(ClaimTypes.Name,$"{user.FirstName} {user.LastName}"), new Claim(ClaimTypes.Email,user.Email), new Claim(ClaimTypes.Role,"Customer") };
        var token = new JwtSecurityToken(configuration["Jwt:Issuer"] ?? "SnapSack", configuration["Jwt:Audience"] ?? "SnapSack.Mobile", claims,
            notBefore: DateTime.UtcNow, expires: expires, signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)), SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
    public static string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
