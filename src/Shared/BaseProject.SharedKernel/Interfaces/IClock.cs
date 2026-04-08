namespace BaseProject.SharedKernel.Interfaces;

/// <summary>
/// Abstraction over system clock for testability.
/// Inject IClock instead of using DateTime.UtcNow directly.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
