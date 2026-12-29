using System.ComponentModel.DataAnnotations;
namespace snap_sack_ecommerce_.DTOs.API.V1.Auth;
public sealed class RegisterRequest
{
 [Required, StringLength(80, MinimumLength=2)] public string FirstName {get;set;}="";
 [Required, StringLength(80, MinimumLength=2)] public string LastName {get;set;}="";
 [Required, EmailAddress, StringLength(254)] public string Email {get;set;}="";
 [Required, Phone, StringLength(32)] public string PhoneNumber {get;set;}="";
 [Required, StringLength(128, MinimumLength=10)] public string Password {get;set;}="";
}
public sealed class LoginRequest { [Required,EmailAddress] public string Email {get;set;}=""; [Required] public string Password {get;set;}=""; }
public sealed class RefreshRequest { [Required] public string RefreshToken {get;set;}=""; }
public sealed record AuthUser(int UserId,string FirstName,string LastName,string Email,string PhoneNumber);
public sealed record TokenResponse(string AccessToken,string RefreshToken,DateTime AccessTokenExpiresAt,DateTime RefreshTokenExpiresAt,AuthUser User);
