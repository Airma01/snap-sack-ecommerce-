using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using snap_sack_ecommerce_.DTOs.API.V1.Common;
namespace snap_sack_ecommerce_.Controllers.API.V1;
[ApiController]
[Route("api/v1/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
    protected IActionResult OkData<T>(T data, string message = "Success") => Ok(ApiResponse<T>.Ok(data, message));
    protected IActionResult Error(int status, string message, object? errors = null) => StatusCode(status, ApiResponse<object>.Fail(message, errors));
}
