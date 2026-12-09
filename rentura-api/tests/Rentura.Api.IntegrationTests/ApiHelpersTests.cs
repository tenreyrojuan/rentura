using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Rentura.Api.Extensions;
using Rentura.Api.Infrastructure;
using Rentura.Domain.Identity;
using Rentura.SharedKernel;

namespace Rentura.Api.IntegrationTests;

public sealed class ApiHelpersTests
{
    [Theory]
    [InlineData("IN_PROGRESS", SampleTicketStatus.InProgress)]
    [InlineData("WAITING_QUOTE", SampleTicketStatus.WaitingQuote)]
    [InlineData("OPEN", SampleTicketStatus.Open)]
    public void EnumQueryParser_WithValidUpperSnakeCase_ShouldParseEnum(
        string rawValue,
        SampleTicketStatus expected)
    {
        var result = EnumQueryParser.Parse<SampleTicketStatus>(rawValue, "status");

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("InProgress")]
    [InlineData("INVALID_STATUS")]
    public void EnumQueryParser_WithInvalidValue_ShouldReturnValidationError(string? rawValue)
    {
        var result = EnumQueryParser.Parse<SampleTicketStatus>(rawValue, "status");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("Query.InvalidEnumValue", result.Error.Code);
    }

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void ToProblem_ShouldMapErrorTypeAndIncludeMessageAndCode(
        ErrorType errorType,
        int expectedStatusCode)
    {
        var error = new Error("Test.Code", "Mensaje en español.", errorType);
        var result = Result.Failure(error);

        var httpResult = result.ToProblem();
        var problemResult = Assert.IsType<ProblemHttpResult>(httpResult);

        Assert.Equal(expectedStatusCode, problemResult.StatusCode);
        Assert.Equal("Mensaje en español.", problemResult.ProblemDetails.Extensions["message"]);
        Assert.Equal("Test.Code", problemResult.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void EnumQueryParser_ToSnakeCaseUpper_ShouldFormatEnumName()
    {
        Assert.Equal("OWNER", EnumQueryParser.ToSnakeCaseUpper(UserRole.Owner));
        Assert.Equal("WAITING_QUOTE", EnumQueryParser.ToSnakeCaseUpper(SampleTicketStatus.WaitingQuote));
        Assert.Equal(
            "\"WAITING_QUOTE\"",
            JsonSerializer.Serialize(
                SampleTicketStatus.WaitingQuote,
                new JsonSerializerOptions
                {
                    Converters =
                    {
                        new System.Text.Json.Serialization.JsonStringEnumConverter(
                            JsonNamingPolicy.SnakeCaseUpper),
                    },
                }));
    }
}
