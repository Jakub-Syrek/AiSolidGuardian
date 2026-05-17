using AiSolidGuardian.Common;
using FluentAssertions;

namespace AiSolidGuardian.Tests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Success_ExposesValue_NoError()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be(42);
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Failure_ExposesError_ThrowsOnValueAccess()
    {
        var result = Result<string>.Failure("boom");

        result.IsFailure.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("boom");

        FluentActions.Invoking(() => _ = result.Value)
            .Should().Throw<InvalidOperationException>()
            .WithMessage("*boom*");
    }
}
