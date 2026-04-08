using BaseProject.Sample.Application.DTOs;
using MediatR;

namespace BaseProject.Sample.Application.Queries.GetAllSamples;

public sealed record GetAllSamplesQuery : IRequest<IReadOnlyList<SampleResponse>>;
