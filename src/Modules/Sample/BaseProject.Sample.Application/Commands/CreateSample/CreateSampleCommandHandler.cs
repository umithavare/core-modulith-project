using BaseProject.Sample.Application.DTOs;
using BaseProject.Sample.Domain.Entities;
using BaseProject.Sample.Domain.Repositories;
using BaseProject.SharedKernel.Interfaces;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Sample.Application.Commands.CreateSample;

public sealed class CreateSampleCommandHandler(
    ISampleRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateSampleCommand, Result<SampleResponse>>
{
    public async Task<Result<SampleResponse>> Handle(
        CreateSampleCommand request, CancellationToken cancellationToken)
    {
        var entity = SampleEntity.Create(request.Name, request.Description);
        await repository.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new SampleResponse(
            entity.Id, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt));
    }
}
