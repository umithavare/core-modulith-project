using BaseProject.Sample.Domain.Entities;
using BaseProject.Sample.Domain.Events;
using FluentAssertions;
using Xunit;

namespace BaseProject.UnitTests.Modules.Sample;

public class SampleEntityTests
{
    [Fact]
    public void Create_ShouldSetPropertiesAndRaiseDomainEvent()
    {
        var entity = SampleEntity.Create("Test", "Description");

        entity.Name.Should().Be("Test");
        entity.Description.Should().Be("Description");
        entity.IsActive.Should().BeTrue();
        entity.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<SampleCreatedDomainEvent>();
    }

    [Fact]
    public void Update_ShouldModifyProperties()
    {
        var entity = SampleEntity.Create("Original", "Desc");
        entity.Update("Updated", "New Desc");

        entity.Name.Should().Be("Updated");
        entity.Description.Should().Be("New Desc");
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveFalse()
    {
        var entity = SampleEntity.Create("Test");
        entity.Deactivate();

        entity.IsActive.Should().BeFalse();
    }
}
