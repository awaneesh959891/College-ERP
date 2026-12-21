using CollegeERP.Domain.Common;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldHaveIsSuccessTrue_AndNoError()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void Failure_ShouldHaveIsFailureTrue_AndPreserveError()
    {
        var error = Error.Validation("tag.invalid", "Tag is invalid.");
        var result = Result.Failure<string>(error);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(error);
        Should.Throw<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void GenericSuccess_ShouldReturnValue()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }
}
