using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.Data;
using snap_sack_ecommerce_.DTOs.API.V1.Auth;
using snap_sack_ecommerce_.Models;
using snap_sack_ecommerce_.Services;
using snap_sack_ecommerce_.ViewModels;
namespace snap_sack_ecommerce_.Controllers.API.V1;
[Route("api/v1/auth")]
public sealed class AuthController(AppDbContext db, IAccountService accounts, ApiTokenService tokens) : ApiControllerBase
{
 [HttpPost("register"),AllowAnonymous]
 public async Task<IActionResult> Register(RegisterRequest request,CancellationToken ct)
 {
  var result=await accounts.RegisterCustomerAsync(new RegisterViewModel { FirstName=request.FirstName,LastName=request.LastName,Email=request.Email,PhoneNumber=request.PhoneNumber,Password=request.Password,ConfirmPassword=request.Password,AcceptTerms=true },ct);
  if(result==RegistrationResult.DuplicateEmail) return Error(409,"Email is already registered.");
  var user=await db.ApplicationUsers.SingleAsync(x=>x.Email==request.Email.Trim().ToLowerInvariant(),ct);
  return OkData(new AuthUser(user.UserId,user.FirstName,user.LastName,user.Email,user.PhoneNumber),"Customer registered successfully");
 }
 [HttpPost("login"),AllowAnonymous]
 public async Task<IActionResult> Login(LoginRequest request,CancellationToken ct)
 {
  var user=await accounts.AuthenticateAsync(request.Email,request.Password,ct);
  if(user is null || user.Role!="Customer") return Error(401,"Invalid email or password.");
  return OkData(await IssueAsync(user,ct),"Login successful");
 }
 [HttpPost("refresh"),AllowAnonymous]
 public async Task<IActionResult> Refresh(RefreshRequest request,CancellationToken ct)
 {
  var hash=ApiTokenService.Hash(request.RefreshToken);
  var old=await db.RefreshTokens.Include(x=>x.User).SingleOrDefaultAsync(x=>x.TokenHash==hash,ct);
  if(old?.User is null || old.User.Role!="Customer" || old.RevokedAt!=null || old.ExpiresAt<=DateTime.UtcNow) return Error(401,"Refresh token is invalid or expired.");
  old.RevokedAt=DateTime.UtcNow;
  var result=await IssueAsync(old.User,ct);
  old.ReplacedByTokenHash=ApiTokenService.Hash(result.RefreshToken);
  await db.SaveChangesAsync(ct);
  return OkData(result,"Token refreshed successfully");
 }
 [HttpPost("logout"),Authorize(AuthenticationSchemes=JwtBearerDefaults.AuthenticationScheme,Roles="Customer")]
 public async Task<IActionResult> Logout(RefreshRequest request,CancellationToken ct)
 {
  var row=await db.RefreshTokens.SingleOrDefaultAsync(x=>x.TokenHash==ApiTokenService.Hash(request.RefreshToken)&&x.UserId==UserId,ct);
  if(row is not null && row.RevokedAt is null) { row.RevokedAt=DateTime.UtcNow; await db.SaveChangesAsync(ct); }
  return OkData(true,"Logged out successfully");
 }
 [HttpGet("me"),Authorize(AuthenticationSchemes=JwtBearerDefaults.AuthenticationScheme,Roles="Customer")]
 public async Task<IActionResult> Me(CancellationToken ct)
 { var u=await db.ApplicationUsers.AsNoTracking().Where(x=>x.UserId==UserId&&x.Role=="Customer").Select(x=>new AuthUser(x.UserId,x.FirstName,x.LastName,x.Email,x.PhoneNumber)).SingleOrDefaultAsync(ct); return u is null?Error(404,"Customer not found."):OkData(u); }
 private async Task<TokenResponse> IssueAsync(ApplicationUser u,CancellationToken ct)
 { var (access,ae)=tokens.CreateAccessToken(u); var refresh=ApiTokenService.CreateRefreshToken(); var re=DateTime.UtcNow.AddDays(7); db.RefreshTokens.Add(new RefreshToken{UserId=u.UserId,TokenHash=ApiTokenService.Hash(refresh),ExpiresAt=re}); await db.SaveChangesAsync(ct); return new TokenResponse(access,refresh,ae,re,new AuthUser(u.UserId,u.FirstName,u.LastName,u.Email,u.PhoneNumber)); }
}
