using BaseProject.SharedKernel.Domain;

namespace BaseProject.Sample.Application.IntegrationEvents;

public sealed record SampleCreatedEvent(Guid SampleId, string Name) : IntegrationEvent;
