using BaseProject.SharedKernel.Results;
using FluentAssertions;
using Xunit;

namespace BaseProject.UnitTests.SharedKernel;

public class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessResult()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_ShouldCreateFailureResult()
    {
        var error = Error.Custom("Test.Error", "Something went wrong");
        var result = Result.Failure(error);

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
    }

    [Fact]
    public void SuccessT_ShouldContainValue()
    {
        var result = Result.Success("hello");

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("hello");
    }

    [Fact]
    public void FailureT_AccessingValue_ShouldThrow()
    {
        var result = Result.Failure<string>(Error.NotFound);

        var act = () => result.Value;
        act.Should().Throw<InvalidOperationException>();
    }
}
