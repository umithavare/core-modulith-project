using BaseProject.Sample.Application.DTOs;
using BaseProject.Sample.Domain.Repositories;
using MediatR;

namespace BaseProject.Sample.Application.Queries.GetAllSamples;

public sealed class GetAllSamplesQueryHandler(
    ISampleRepository repository)
    : IRequestHandler<GetAllSamplesQuery, IReadOnlyList<SampleResponse>>
{
    public async Task<IReadOnlyList<SampleResponse>> Handle(
        GetAllSamplesQuery request, CancellationToken cancellationToken)
    {
        var entities = await repository.GetAllAsync(cancellationToken);

        return entities.Select(e => new SampleResponse(
            e.Id, e.Name, e.Description, e.IsActive, e.CreatedAt)).ToList();
    }
}
