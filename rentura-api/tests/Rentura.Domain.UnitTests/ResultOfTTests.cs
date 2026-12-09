using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests;

public sealed class ResultOfTTests
{
    [Fact]
    public void Success_ShouldExposeValueAndErrorNone()
    {
        var result = Result.Success("Rentura");

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal("Rentura", result.Value);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_AccessingValue_ShouldThrowInvalidOperationException()
    {
        var error = Error.NotFound("Item.Missing", "No existe.");
        var result = Result.Failure<string>(error);

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Create_WithNonNullValue_ShouldReturnSuccess()
    {
        var result = Result.Create<int?>(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Create_WithNullValue_ShouldReturnFailureWithNullValueError()
    {
        var result = Result.Create<string>(null);

        Assert.True(result.IsFailure);
        Assert.Equal(Error.NullValue, result.Error);
    }

    [Fact]
    public void ImplicitConversionFromValue_ShouldCreateSuccess()
    {
        Result<int> result = 99;

        Assert.True(result.IsSuccess);
        Assert.Equal(99, result.Value);
    }

    [Fact]
    public void ImplicitConversionFromNullValue_ShouldCreateFailure()
    {
        string? raw = null;

        Result<string> result = raw;

        Assert.True(result.IsFailure);
        Assert.Equal(Error.NullValue, result.Error);
    }

    [Fact]
    public void ImplicitConversionFromError_ShouldCreateFailure()
    {
        var error = Error.Conflict("Unit.Busy", "Unidad ocupada.");

        Result<string> result = error;

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }
}
