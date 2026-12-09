using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests;

public sealed class GuardTests
{
    private static readonly Error SampleError = Error.Validation("Guard.Sample", "Error de prueba.");

    [Fact]
    public void Against_ShouldFailWhenConditionIsTrueAndSucceedWhenFalse()
    {
        var failed = Guard.Against(true, SampleError);
        var succeeded = Guard.Against(false, SampleError);

        Assert.True(failed.IsFailure);
        Assert.Equal(SampleError, failed.Error);
        Assert.True(succeeded.IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AgainstNullOrWhiteSpace_WhenInvalid_ShouldReturnFailure(string? value)
    {
        var result = Guard.AgainstNullOrWhiteSpace(value, SampleError);

        Assert.True(result.IsFailure);
        Assert.Equal(SampleError, result.Error);
    }

    [Fact]
    public void AgainstNullOrWhiteSpace_WhenValid_ShouldReturnSuccess()
    {
        var result = Guard.AgainstNullOrWhiteSpace("Calle Falsa 123", SampleError);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void AgainstNegative_ShouldFailBelowZeroAndSucceedAtOrAboveZero()
    {
        Assert.True(Guard.AgainstNegative(-0.01m, SampleError).IsFailure);
        Assert.True(Guard.AgainstNegative(0m, SampleError).IsSuccess);
        Assert.True(Guard.AgainstNegative(150.50m, SampleError).IsSuccess);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void AgainstOutOfRange_ShouldRespectInclusiveBounds(int value, bool expectedSuccess)
    {
        var result = Guard.AgainstOutOfRange(value, 1, 10, SampleError);

        Assert.Equal(expectedSuccess, result.IsSuccess);
    }

    [Fact]
    public void FirstFailureOrSuccess_ShouldReturnFirstFailureInOrder()
    {
        var firstError = Error.Validation("First", "Primero");
        var secondError = Error.Conflict("Second", "Segundo");

        var result = Guard.FirstFailureOrSuccess(
            Result.Success(),
            Result.Failure(firstError),
            Result.Failure(secondError));

        Assert.True(result.IsFailure);
        Assert.Equal(firstError, result.Error);
    }

    [Fact]
    public void FirstFailureOrSuccess_WhenAllSucceed_ShouldReturnSuccess()
    {
        var result = Guard.FirstFailureOrSuccess(
            Result.Success(),
            Result.Success());

        Assert.True(result.IsSuccess);
    }
}
