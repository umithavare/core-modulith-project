using BaseProject.SharedKernel.Domain;

namespace BaseProject.Sample.Domain.Entities;

public sealed class SampleEntity : AggregateRoot, IAuditableEntity, ISoftDeletable
{
    private SampleEntity() { } // EF Core

    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    // IAuditableEntity
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public string? LastModifiedBy { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public static SampleEntity Create(string name, string? description = null)
    {
        var entity = new SampleEntity
        {
            Name = name,
            Description = description,
            IsActive = true
        };

        entity.AddDomainEvent(new Events.SampleCreatedDomainEvent(entity.Id, name));
        return entity;
    }

    public void Update(string name, string? description)
    {
        Name = name;
        Description = description;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
