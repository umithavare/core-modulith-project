using BaseProject.Sample.Application.DTOs;
using BaseProject.Sample.Domain.Repositories;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Sample.Application.Queries.GetSample;

public sealed class GetSampleQueryHandler(
    ISampleRepository repository)
    : IRequestHandler<GetSampleQuery, Result<SampleResponse>>
{
    public async Task<Result<SampleResponse>> Handle(
        GetSampleQuery request, CancellationToken cancellationToken)
    {
        var entity = await repository.GetByIdAsync(request.Id, cancellationToken);

        if (entity is null)
            return Result.Failure<SampleResponse>(Error.NotFound);

        return Result.Success(new SampleResponse(
            entity.Id, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt));
    }
}
