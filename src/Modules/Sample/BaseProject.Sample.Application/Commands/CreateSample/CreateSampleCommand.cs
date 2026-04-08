using BaseProject.Sample.Application.DTOs;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Sample.Application.Commands.CreateSample;

public sealed record CreateSampleCommand(
    string Name,
    string? Description) : IRequest<Result<SampleResponse>>;
