using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldSetIsSuccessTrueAndErrorNone()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_ShouldSetIsFailureTrueAndExposeError()
    {
        var error = Error.Validation("Test.Invalid", "Dato inválido.");

        var result = Result.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void ImplicitConversionFromError_ShouldCreateFailureResult()
    {
        var error = Error.Forbidden("Auth.Forbidden", "Sin permisos.");

        Result result = error;

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void Constructor_WhenSuccessWithError_ShouldThrowArgumentException()
    {
        var error = Error.Failure("Test.Error", "Falla.");

        Assert.Throws<ArgumentException>(() => new TestableResult(true, error));
    }

    [Fact]
    public void Constructor_WhenFailureWithNoneError_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new TestableResult(false, Error.None));
    }

    private sealed class TestableResult : Result
    {
        public TestableResult(bool isSuccess, Error error)
            : base(isSuccess, error)
        {
        }
    }
}
