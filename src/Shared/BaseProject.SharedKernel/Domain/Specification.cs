using System.Linq.Expressions;

namespace BaseProject.SharedKernel.Domain;

/// <summary>
/// Base specification for composable, reusable query expressions.
/// Encapsulates filtering criteria, ordering, and includes for EF Core queries.
/// </summary>
public abstract class Specification<T> where T : class
{
    public Expression<Func<T, bool>>? Criteria { get; protected init; }

    public List<Expression<Func<T, object>>> Includes { get; } = [];

    public List<string> IncludeStrings { get; } = [];

    public Expression<Func<T, object>>? OrderBy { get; protected init; }

    public Expression<Func<T, object>>? OrderByDescending { get; protected init; }

    public int? Take { get; protected init; }

    public int? Skip { get; protected init; }

    public bool AsNoTracking { get; protected init; } = true;

    /// <summary>
    /// Combines two specifications with AND logic.
    /// </summary>
    public Specification<T> And(Specification<T> other)
        => new CompositeSpecification<T>(this, other, CompositeOperator.And);

    /// <summary>
    /// Combines two specifications with OR logic.
    /// </summary>
    public Specification<T> Or(Specification<T> other)
        => new CompositeSpecification<T>(this, other, CompositeOperator.Or);
}

internal enum CompositeOperator { And, Or }

internal sealed class CompositeSpecification<T>(
    Specification<T> left,
    Specification<T> right,
    CompositeOperator op) : Specification<T> where T : class
{
    private Expression<Func<T, bool>>? _criteria;

    public new Expression<Func<T, bool>>? Criteria
    {
        get
        {
            if (_criteria is not null) return _criteria;

            if (left.Criteria is null) return right.Criteria;
            if (right.Criteria is null) return left.Criteria;

            var param = Expression.Parameter(typeof(T), "x");
            var leftBody = Expression.Invoke(left.Criteria, param);
            var rightBody = Expression.Invoke(right.Criteria, param);

            var combined = op == CompositeOperator.And
                ? Expression.AndAlso(leftBody, rightBody)
                : Expression.OrElse(leftBody, rightBody);

            _criteria = Expression.Lambda<Func<T, bool>>(combined, param);
            return _criteria;
        }
    }
}
