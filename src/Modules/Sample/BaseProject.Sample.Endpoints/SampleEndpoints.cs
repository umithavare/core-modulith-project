using BaseProject.Sample.Application.Commands.CreateSample;
using BaseProject.Sample.Application.DTOs;
using BaseProject.Sample.Application.Queries.GetAllSamples;
using BaseProject.Sample.Application.Queries.GetSample;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace BaseProject.Sample.Endpoints;

public static class SampleEndpoints
{
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/samples")
            .WithTags("Samples")
            .RequireAuthorization();

        group.MapGet("/", GetAll)
            .WithName("GetAllSamples")
            .WithSummary("Get all sample entities")
            .Produces<IReadOnlyList<SampleResponse>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetById)
            .WithName("GetSampleById")
            .WithSummary("Get a sample entity by ID")
            .Produces<SampleResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", Create)
            .WithName("CreateSample")
            .WithSummary("Create a new sample entity")
            .Produces<SampleResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> GetAll(
        ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAllSamplesQuery(), cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetById(
        Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSampleQuery(id), cancellationToken);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.NotFound(result.Error);
    }

    private static async Task<IResult> Create(
        CreateSampleCommand command, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess
            ? Results.Created($"/api/v1/samples/{result.Value.Id}", result.Value)
            : Results.BadRequest(result.Error);
    }
}
