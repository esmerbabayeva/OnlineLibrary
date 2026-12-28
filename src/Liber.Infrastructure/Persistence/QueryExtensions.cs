using Liber.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal static class QueryExtensions
{
    public static async Task<PagedResult<T>> ToPageAsync<T>(this IQueryable<T> source, IPagedQuery query, CancellationToken ct)
    {
        var total = await source.CountAsync(ct);
        var items = await source.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        return new PagedResult<T>(items, query.Page, query.PageSize, total);
    }
}
