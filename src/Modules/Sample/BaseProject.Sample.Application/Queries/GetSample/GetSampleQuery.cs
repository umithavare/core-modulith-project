using BaseProject.Sample.Application.DTOs;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Sample.Application.Queries.GetSample;

public sealed record GetSampleQuery(Guid Id) : IRequest<Result<SampleResponse>>;
