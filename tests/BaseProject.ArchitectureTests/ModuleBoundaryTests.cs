using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace BaseProject.ArchitectureTests;

public class ModuleBoundaryTests
{
    private static readonly System.Reflection.Assembly SampleDomain =
        typeof(BaseProject.Sample.Domain.Entities.SampleEntity).Assembly;

    private static readonly System.Reflection.Assembly IdentityDomain =
        typeof(BaseProject.Identity.Domain.Entities.ApplicationUser).Assembly;

    [Fact]
    public void SampleDomain_ShouldNotDependOn_IdentityModule()
    {
        var result = Types.InAssembly(SampleDomain)
            .ShouldNot()
            .HaveDependencyOn("BaseProject.Identity.Domain")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Sample module must not depend on Identity module's domain");
    }

    [Fact]
    public void IdentityDomain_ShouldNotDependOn_SampleModule()
    {
        var result = Types.InAssembly(IdentityDomain)
            .ShouldNot()
            .HaveDependencyOn("BaseProject.Sample.Domain")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Identity module must not depend on Sample module's domain");
    }

    [Fact]
    public void DomainLayer_ShouldNotDependOn_Infrastructure()
    {
        var result = Types.InAssembly(SampleDomain)
            .ShouldNot()
            .HaveDependencyOn("BaseProject.Infrastructure")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Domain layer must not depend on Infrastructure layer");
    }

    [Fact]
    public void DomainLayer_ShouldNotDependOn_ApplicationLayer()
    {
        var result = Types.InAssembly(SampleDomain)
            .ShouldNot()
            .HaveDependencyOn("BaseProject.Sample.Application")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Domain layer must not depend on Application layer");
    }
}
