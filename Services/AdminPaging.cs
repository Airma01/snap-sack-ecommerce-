using Microsoft.EntityFrameworkCore;
using snap_sack_ecommerce_.ViewModels.Admin;

namespace snap_sack_ecommerce_.Services;

public static class AdminPaging
{
    public static async Task<(List<T> Items, PaginationViewModel Page)> ApplyAsync<T>(
        IQueryable<T> query,
        int requestedPage,
        IReadOnlyDictionary<string, string?> routeValues,
        CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)AdminPageConstants.PageSize));
        var page = Math.Clamp(requestedPage, 1, totalPages);
        var items = await query.Skip((page - 1) * AdminPageConstants.PageSize)
            .Take(AdminPageConstants.PageSize)
            .ToListAsync(cancellationToken);
        return (items, new PaginationViewModel(page, totalPages, routeValues));
    }
}
