using Microsoft.AspNetCore.Authentication.JwtBearer;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.EntityFrameworkCore;using Npgsql;using snap_sack_ecommerce_.Data;using snap_sack_ecommerce_.DTOs.API.V1;
namespace snap_sack_ecommerce_.Controllers.API.V1;
[Authorize(AuthenticationSchemes=JwtBearerDefaults.AuthenticationScheme,Roles="Customer")]
[Route("api/v1/profile")]
public sealed class ProfileController(AppDbContext db):ApiControllerBase
{
 [HttpGet] public async Task<IActionResult> Get(CancellationToken ct){var u=await db.ApplicationUsers.AsNoTracking().Where(x=>x.UserId==UserId&&x.Role=="Customer").Select(x=>new{x.UserId,x.FirstName,x.LastName,x.Email,x.PhoneNumber,x.CreatedAt}).SingleOrDefaultAsync(ct);return u is null?Error(404,"Customer not found."):OkData(u);}
 [HttpPut] public async Task<IActionResult> Update(ProfileRequest r,CancellationToken ct){var u=await db.ApplicationUsers.SingleOrDefaultAsync(x=>x.UserId==UserId&&x.Role=="Customer",ct);if(u is null)return Error(404,"Customer not found.");var email=r.Email.Trim().ToLowerInvariant();if(await db.ApplicationUsers.AnyAsync(x=>x.UserId!=UserId&&x.Email.ToLower()==email,ct))return Error(409,"Email is already in use.");u.FirstName=r.FirstName.Trim();u.LastName=r.LastName.Trim();u.Email=email;u.PhoneNumber=r.PhoneNumber.Trim();try{await db.SaveChangesAsync(ct);}catch(DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }){return Error(409,"Email is already in use.");}return OkData(new{u.UserId,u.FirstName,u.LastName,u.Email,u.PhoneNumber,u.CreatedAt},"Profile updated");}
}
