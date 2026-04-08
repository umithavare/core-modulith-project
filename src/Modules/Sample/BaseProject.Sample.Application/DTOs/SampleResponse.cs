namespace BaseProject.Sample.Application.DTOs;

public sealed record SampleResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAt);
