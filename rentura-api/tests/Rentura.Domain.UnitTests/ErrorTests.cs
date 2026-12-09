using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests;

public sealed class ErrorTests
{
    [Fact]
    public void Factories_ShouldCreateErrorsWithExpectedTypes()
    {
        var validation = Error.Validation("Code.Validation", "Error de validación");
        var notFound = Error.NotFound("Code.NotFound", "No encontrado");
        var conflict = Error.Conflict("Code.Conflict", "Conflicto");
        var unauthorized = Error.Unauthorized("Code.Unauthorized", "No autorizado");
        var forbidden = Error.Forbidden("Code.Forbidden", "Prohibido");
        var failure = Error.Failure("Code.Failure", "Falla general");

        Assert.Equal(ErrorType.Validation, validation.Type);
        Assert.Equal("Code.Validation", validation.Code);
        Assert.Equal("Error de validación", validation.Message);

        Assert.Equal(ErrorType.NotFound, notFound.Type);
        Assert.Equal(ErrorType.Conflict, conflict.Type);
        Assert.Equal(ErrorType.Unauthorized, unauthorized.Type);
        Assert.Equal(ErrorType.Forbidden, forbidden.Type);
        Assert.Equal(ErrorType.Failure, failure.Type);
    }

    [Fact]
    public void None_And_NullValue_ShouldHaveExpectedValues()
    {
        Assert.Equal(string.Empty, Error.None.Code);
        Assert.Equal(string.Empty, Error.None.Message);
        Assert.Equal(ErrorType.Failure, Error.None.Type);

        Assert.Equal("Error.NullValue", Error.NullValue.Code);
        Assert.Equal(ErrorType.Validation, Error.NullValue.Type);
        Assert.False(string.IsNullOrWhiteSpace(Error.NullValue.Message));
    }

    [Fact]
    public void Equality_ShouldCompareByValue()
    {
        var first = Error.Conflict("Lease.Overlap", "El contrato se superpone.");
        var second = Error.Conflict("Lease.Overlap", "El contrato se superpone.");
        var different = Error.NotFound("Lease.Overlap", "El contrato se superpone.");

        Assert.Equal(first, second);
        Assert.NotEqual(first, different);
    }
}
