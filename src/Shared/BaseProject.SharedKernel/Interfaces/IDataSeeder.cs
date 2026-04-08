namespace BaseProject.SharedKernel.Interfaces;

/// <summary>
/// Implement this interface in each module to provide seed data.
/// Seeders run in Order ascending at application startup.
/// </summary>
public interface IDataSeeder
{
    int Order { get; }
    Task SeedAsync(CancellationToken cancellationToken = default);
}
