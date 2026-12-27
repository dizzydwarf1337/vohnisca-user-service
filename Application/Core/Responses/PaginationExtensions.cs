using Application.Core.Requests;
using Microsoft.EntityFrameworkCore;

namespace Application.Core.Responses;

public static class PaginationExtensions
{
    // The query comes ordered: a page of an unordered one is any rows at all.
    public static async Task<PaginationResponse<T>> ToPageAsync<T>(this IQueryable<T> query, PaginationSpecification pagination, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var pages = (int)Math.Ceiling(total / (double)pagination.PageSize);
        var items = await query.Skip((pagination.Page - 1) * pagination.PageSize).Take(pagination.PageSize).ToArrayAsync(ct);
        return new PaginationResponse<T>(pagination.Page, pagination.PageSize, pagination.Page < pages, pages, items);
    }

    public static PaginationResponse<TOut> Map<T, TOut>(this PaginationResponse<T> page, Func<T, TOut> map)
        => new(page.Page, page.PageSize, page.HasNextPage, page.PagesCount, page.Items.Select(map).ToArray());
}
