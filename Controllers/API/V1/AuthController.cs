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
  await using var transaction=await db.Database.BeginTransactionAsync(ct);
  var old=await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(x=>x.TokenHash==hash,ct);
  var now=DateTime.UtcNow;
  if(old is null || old.ExpiresAt<=now) return Error(401,"Refresh token is invalid or expired.");

  // The conditional update is the single-use gate. Only one concurrent request can change
  // this row from active to revoked and proceed with issuing a replacement.
  var claimed=await db.RefreshTokens.Where(x=>x.RefreshTokenId==old.RefreshTokenId&&x.RevokedAt==null&&x.ExpiresAt>now)
   .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.RevokedAt,now),ct);
  if(claimed!=1)
  {
   var latest=await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(x=>x.RefreshTokenId==old.RefreshTokenId,ct);
   if(latest?.RevokedAt!=null)
    await db.RefreshTokens.Where(x=>x.UserId==old.UserId&&x.RevokedAt==null)
     .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.RevokedAt,now),ct);
   await transaction.CommitAsync(ct);
   return Error(401,"Refresh token is invalid or expired.");
  }

  var user=await db.ApplicationUsers.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==old.UserId&&x.Role=="Customer",ct);
  if(user is null) { await transaction.RollbackAsync(ct); return Error(401,"Refresh token is invalid or expired."); }
  var result=CreateTokenResponse(user);
  db.RefreshTokens.Add(new RefreshToken{UserId=user.UserId,TokenHash=ApiTokenService.Hash(result.RefreshToken),ExpiresAt=result.RefreshTokenExpiresAt});
  await db.SaveChangesAsync(ct);
  await db.RefreshTokens.Where(x=>x.RefreshTokenId==old.RefreshTokenId)
   .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.ReplacedByTokenHash,ApiTokenService.Hash(result.RefreshToken)),ct);
  await transaction.CommitAsync(ct);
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
 { var result=CreateTokenResponse(u); db.RefreshTokens.Add(new RefreshToken{UserId=u.UserId,TokenHash=ApiTokenService.Hash(result.RefreshToken),ExpiresAt=result.RefreshTokenExpiresAt}); await db.SaveChangesAsync(ct); return result; }
 private TokenResponse CreateTokenResponse(ApplicationUser u)
 { var (access,ae)=tokens.CreateAccessToken(u); var refresh=ApiTokenService.CreateRefreshToken(); var re=DateTime.UtcNow.AddDays(7); return new TokenResponse(access,refresh,ae,re,new AuthUser(u.UserId,u.FirstName,u.LastName,u.Email,u.PhoneNumber)); }
}
