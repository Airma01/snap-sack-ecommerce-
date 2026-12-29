namespace snap_sack_ecommerce_.DTOs.API.V1.Common;
public sealed record ApiResponse<T>(bool Success, string Message, T? Data, object? Errors)
{
    public static ApiResponse<T> Ok(T data, string message = "Success") => new(true, message, data, null);
    public static ApiResponse<T> Fail(string message, object? errors = null) => new(false, message, default, errors);
}
public sealed record PageDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
