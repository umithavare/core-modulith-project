using BaseProject.Sample.Domain.Entities;

namespace BaseProject.Sample.Domain.Repositories;

public interface ISampleRepository
{
    Task<SampleEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SampleEntity>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(SampleEntity entity, CancellationToken cancellationToken = default);
    void Update(SampleEntity entity);
    void Delete(SampleEntity entity);
}
