using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace BaseProject.ArchitectureTests;

public class CleanArchitectureTests
{
    private static readonly System.Reflection.Assembly SharedKernel =
        typeof(BaseProject.SharedKernel.Domain.BaseEntity).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotDependOn_AnyModule()
    {
        var result = Types.InAssembly(SharedKernel)
            .ShouldNot()
            .HaveDependencyOnAny(
                "BaseProject.Identity.Domain",
                "BaseProject.Identity.Application",
                "BaseProject.Identity.Infrastructure",
                "BaseProject.Sample.Domain",
                "BaseProject.Sample.Application",
                "BaseProject.Sample.Infrastructure",
                "BaseProject.Infrastructure")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "SharedKernel must not depend on any module or infrastructure");
    }

    [Fact]
    public void SharedKernel_ShouldNotDependOn_AspNetCore()
    {
        var result = Types.InAssembly(SharedKernel)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "SharedKernel must not depend on ASP.NET Core");
    }
}
