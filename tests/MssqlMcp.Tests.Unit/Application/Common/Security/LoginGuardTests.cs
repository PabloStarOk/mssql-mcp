using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Security;

namespace MssqlMcp.Tests.Unit.Application.Common.Security;

public class LoginGuardTests
{
    [Fact]
    public void Evaluate_ReadOnlyLogin_Succeeds()
    {
        // Act
        Result result = LoginGuard.Evaluate(new LoginPermissions(false, false, []));

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Evaluate_SysAdmin_IsForbiddenAndNamesIt()
    {
        // Act
        Result result = LoginGuard.Evaluate(new LoginPermissions(true, false, []));

        // Assert
        Assert.Equal(ErrorType.Forbidden, result.Error?.Type);
        Assert.Contains("sysadmin", result.Error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_DbOwner_IsForbiddenAndNamesIt()
    {
        // Act
        Result result = LoginGuard.Evaluate(new LoginPermissions(false, true, []));

        // Assert
        Assert.Equal(ErrorType.Forbidden, result.Error?.Type);
        Assert.Contains("db_owner", result.Error?.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("INSERT")]
    [InlineData("UPDATE")]
    [InlineData("DELETE")]
    [InlineData("ALTER")]
    [InlineData("CONTROL")]
    [InlineData("EXECUTE")]
    [InlineData("CREATE TABLE")]
    [InlineData("ALTER ANY SCHEMA")]
    [InlineData("TAKE OWNERSHIP")]
    public void Evaluate_AnyWritePermission_IsForbiddenAndNamesIt(string permission)
    {
        // Act
        Result result = LoginGuard.Evaluate(new LoginPermissions(false, false, [permission]));

        // Assert
        Assert.Equal(ErrorType.Forbidden, result.Error?.Type);
        Assert.Contains(permission, result.Error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_SeveralFindings_ListsThemAllInAStableOrder()
    {
        // Arrange
        LoginPermissions permissions = new LoginPermissions(true, true, ["UPDATE", "DELETE", "INSERT"]);

        // Act
        Result first = LoginGuard.Evaluate(permissions);
        Result second = LoginGuard.Evaluate(new LoginPermissions(true, true, ["INSERT", "DELETE", "UPDATE"]));

        // Assert
        Assert.Contains("sysadmin, db_owner, DELETE, INSERT, UPDATE", first.Error?.Message, StringComparison.Ordinal);
        Assert.Equal(first.Error?.Message, second.Error?.Message);
    }

    [Fact]
    public void Evaluate_Forbidden_HasTheGuardCodeAndSpanishAdvice()
    {
        // Act
        Result result = LoginGuard.Evaluate(new LoginPermissions(false, true, []));

        // Assert
        Assert.Equal("LoginGuard.LoginCanWrite", result.Error?.Code);
        Assert.Contains("db_datareader", result.Error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_NullPermissions_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => LoginGuard.Evaluate(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }
}
