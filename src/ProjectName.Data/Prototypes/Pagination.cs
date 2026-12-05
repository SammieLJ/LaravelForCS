using Microsoft.EntityFrameworkCore;

namespace ProjectName.Data.Prototypes;

/// <summary>One page of results. Prototype.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, int Number, int Size, int Total);

/// <summary>Prototype pagination for ordered queries.</summary>
public static class Pagination
{
    /// <summary>Returns a one-based page. The count and the items are read by two separate queries.</summary>
    public static async Task<Page<T>> PaginateAsync<T>(
        this IOrderedQueryable<T> query,
        int number,
        int size,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip(checked((number - 1) * size)).Take(size).ToListAsync(cancellationToken);
        return new Page<T>(items, number, size, total);
    }
}
