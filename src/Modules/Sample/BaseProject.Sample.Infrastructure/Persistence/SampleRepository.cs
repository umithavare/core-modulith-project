using BaseProject.Sample.Domain.Entities;
using BaseProject.Sample.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BaseProject.Sample.Infrastructure.Persistence;

public sealed class SampleRepository(SampleDbContext dbContext) : ISampleRepository
{
    public async Task<SampleEntity?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Samples.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SampleEntity>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.Samples.ToListAsync(cancellationToken);

    public async Task AddAsync(
        SampleEntity entity, CancellationToken cancellationToken = default) =>
        await dbContext.Samples.AddAsync(entity, cancellationToken);

    public void Update(SampleEntity entity) =>
        dbContext.Samples.Update(entity);

    public void Delete(SampleEntity entity) =>
        dbContext.Samples.Remove(entity);
}
