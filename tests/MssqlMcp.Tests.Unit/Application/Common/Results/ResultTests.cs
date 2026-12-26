using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Tests.Unit.Application.Common.Results;

public class ResultTests
{
    private static readonly Error NotFoundError = new Error(ErrorType.NotFound, "Table.NotFound", "La tabla no existe.");

    [Fact]
    public void Success_Always_IsSuccessWithoutError()
    {
        // Act
        Result result = Result.Success;

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Success_AccessedTwice_ReturnsTheSharedInstance()
    {
        // Act
        Result first = Result.Success;
        Result second = Result.Success;

        // Assert
        Assert.Same(first, second);
    }

    [Fact]
    public void Failure_WithError_IsFailureWithThatError()
    {
        // Act
        Result result = Result.Failure(NotFoundError);

        // Assert
        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Same(NotFoundError, result.Error);
    }

    [Fact]
    public void ImplicitConversion_FromError_ReturnsFailureWithThatError()
    {
        // Act
        Result result = NotFoundError;

        // Assert
        Assert.True(result.IsFailure);
        Assert.Same(NotFoundError, result.Error);
    }
}
