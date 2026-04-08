using BaseProject.SharedKernel.Domain;

namespace BaseProject.Sample.Domain.Events;

public sealed record SampleCreatedDomainEvent(Guid SampleId, string Name) : DomainEvent;
