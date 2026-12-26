using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Tests.Unit.Application.Common.Results;

public class ResultOfTTests
{
    private static readonly Error ValidationError = new Error(
        ErrorType.Validation,
        "Query.Invalid",
        "La consulta no es válida.");

    [Fact]
    public void Success_WithValue_IsSuccessAndExposesTheValue()
    {
        // Arrange
        const string expected = "pong";

        // Act
        Result<string> result = Result<string>.Success(expected);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void Success_NullValue_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => Result<string>.Success(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void Failure_WithError_IsFailureWithThatError()
    {
        // Act
        Result<string> result = Result<string>.Failure(ValidationError);

        // Assert
        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Same(ValidationError, result.Error);
    }

    [Fact]
    public void Value_FailedResult_ThrowsInvalidOperationException()
    {
        // Arrange
        Result<string> result = ValidationError;

        // Act
        Exception? exception = Record.Exception(() => result.Value);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact]
    public void ImplicitConversion_FromValue_ReturnsSuccessWithThatValue()
    {
        // Arrange
        const int expected = 42;

        // Act
        Result<int> result = expected;

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromError_ReturnsFailureWithThatError()
    {
        // Act
        Result<int> result = ValidationError;

        // Assert
        Assert.True(result.IsFailure);
        Assert.Same(ValidationError, result.Error);
    }

    [Fact]
    public void ImplicitConversion_ToNonGenericResult_KeepsTheError()
    {
        // Arrange
        Result<int> failed = ValidationError;

        // Act
        Result result = failed;

        // Assert
        Assert.True(result.IsFailure);
        Assert.Same(ValidationError, result.Error);
    }

    [Fact]
    public void ToString_FailedResult_DoesNotThrow()
    {
        // Arrange
        Result<string> result = ValidationError;

        // Act
        Exception? exception = Record.Exception(() => result.ToString());

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void ToString_SuccessfulResult_IncludesTheValue()
    {
        // Arrange
        Result<string> result = "pong";

        // Act
        string text = result.ToString();

        // Assert
        Assert.Contains("pong", text);
    }

    [Fact]
    public void ToString_FailedResult_IncludesTheErrorCode()
    {
        // Arrange
        Result<string> result = ValidationError;

        // Act
        string text = result.ToString();

        // Assert
        Assert.Contains(ValidationError.Code, text);
    }

    [Fact]
    public void Equals_TwoSuccessesWithTheSameValue_AreEqual()
    {
        // Arrange
        Result<string> first = "a";
        Result<string> second = "a";

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Equals_TwoFailuresWithTheSameError_AreEqual()
    {
        // Arrange
        Result<string> first = ValidationError;
        Result<string> second = ValidationError;

        // Assert
        Assert.Equal(first, second);
    }
}
