using BaseProject.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BaseProject.Infrastructure.Database;

/// <summary>
/// EF Core extension methods to evaluate Specification objects against IQueryable.
/// </summary>
public static class SpecificationExtensions
{
    /// <summary>
    /// Applies a specification to an IQueryable, including criteria,
    /// ordering, includes, pagination, and tracking behavior.
    /// </summary>
    public static IQueryable<T> Apply<T>(
        this IQueryable<T> query, Specification<T> spec) where T : class
    {
        if (spec.AsNoTracking)
            query = query.AsNoTracking();

        if (spec.Criteria is not null)
            query = query.Where(spec.Criteria);

        foreach (var include in spec.Includes)
            query = query.Include(include);

        foreach (var includeString in spec.IncludeStrings)
            query = query.Include(includeString);

        if (spec.OrderBy is not null)
            query = query.OrderBy(spec.OrderBy);
        else if (spec.OrderByDescending is not null)
            query = query.OrderByDescending(spec.OrderByDescending);

        if (spec.Skip.HasValue)
            query = query.Skip(spec.Skip.Value);

        if (spec.Take.HasValue)
            query = query.Take(spec.Take.Value);

        return query;
    }

    /// <summary>
    /// Applies a specification and returns the first matching entity, or null.
    /// </summary>
    public static Task<T?> FirstOrDefaultAsync<T>(
        this IQueryable<T> query,
        Specification<T> spec,
        CancellationToken cancellationToken = default) where T : class
    {
        return query.Apply(spec).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Applies a specification and returns all matching entities.
    /// </summary>
    public static Task<List<T>> ToListAsync<T>(
        this IQueryable<T> query,
        Specification<T> spec,
        CancellationToken cancellationToken = default) where T : class
    {
        return query.Apply(spec).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Applies a specification and returns the count of matching entities.
    /// </summary>
    public static Task<int> CountAsync<T>(
        this IQueryable<T> query,
        Specification<T> spec,
        CancellationToken cancellationToken = default) where T : class
    {
        // Count only needs criteria, no ordering/paging
        var countQuery = query.AsQueryable();
        if (spec.Criteria is not null)
            countQuery = countQuery.Where(spec.Criteria);
        return countQuery.CountAsync(cancellationToken);
    }

    /// <summary>
    /// Applies a specification and checks if any matching entity exists.
    /// </summary>
    public static Task<bool> AnyAsync<T>(
        this IQueryable<T> query,
        Specification<T> spec,
        CancellationToken cancellationToken = default) where T : class
    {
        var anyQuery = query.AsQueryable();
        if (spec.Criteria is not null)
            anyQuery = anyQuery.Where(spec.Criteria);
        return anyQuery.AnyAsync(cancellationToken);
    }
}
