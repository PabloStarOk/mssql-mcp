using MssqlMcp.Application.Common.Results;
using MssqlMcp.Infrastructure.Queries;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Tests.Unit.Infrastructure.SqlServer;

public class SqlErrorMapperTests
{
    [Fact]
    public void Map_TimeoutNumber_IsATimeoutError()
    {
        // Act
        Error error = SqlErrorMapper.Map(-2, "Execution Timeout Expired.");

        // Assert
        Assert.Equal(ErrorType.Timeout, error.Type);
    }

    [Theory]
    [InlineData(-1)] // red / servidor no encontrado
    [InlineData(2)]
    [InlineData(53)]
    [InlineData(258)]
    [InlineData(10060)]
    [InlineData(10061)] // conexión rechazada
    [InlineData(18456)] // inicio de sesión fallido
    [InlineData(4060)] // base de datos inaccesible para el login
    public void Map_ConnectionNumbers_AreUnavailable(int number)
    {
        // Act
        Error error = SqlErrorMapper.Map(number, "mensaje original");

        // Assert
        Assert.Equal(ErrorType.Unavailable, error.Type);
        Assert.Contains(number.ToString(System.Globalization.CultureInfo.InvariantCulture), error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Login failed for user 'spike_reader'. Server=10.0.0.5;Password=s3cret")]
    [InlineData("A network-related error. Data Source=db.internal;User Id=admin;Password=s3cret")]
    public void Map_ConnectionErrors_NeverCarryTheOriginalText(string original)
    {
        // Act
        Error error = SqlErrorMapper.Map(18456, original);

        // Assert
        Assert.DoesNotContain("s3cret", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("spike_reader", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("10.0.0.5", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("db.internal", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(229)] // permiso SELECT denegado en un objeto
    [InlineData(230)] // en una columna
    [InlineData(262)]
    [InlineData(297)]
    [InlineData(300)]
    [InlineData(916)]
    public void Map_PermissionNumbers_AreForbiddenWithNumberAndMessage(int number)
    {
        // Act
        Error error = SqlErrorMapper.Map(number, "The SELECT permission was denied on the object 'Salaries'.");

        // Assert
        Assert.Equal(ErrorType.Forbidden, error.Type);
        Assert.Contains("The SELECT permission was denied", error.Message, StringComparison.Ordinal);
        Assert.Contains(number.ToString(System.Globalization.CultureInfo.InvariantCulture), error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(102)] // sintaxis
    [InlineData(207)] // columna inválida
    [InlineData(208)] // objeto inválido
    [InlineData(8134)] // división entre cero
    public void Map_OtherNumbers_AreQueryFailuresWithNumberAndMessage(int number)
    {
        // Act
        Error error = SqlErrorMapper.Map(number, "Invalid object name 'sales.Nope'.");

        // Assert
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Contains("Invalid object name 'sales.Nope'.", error.Message, StringComparison.Ordinal);
        Assert.Contains(number.ToString(System.Globalization.CultureInfo.InvariantCulture), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Map_MultiLineMessage_KeepsOnlyTheFirstLine()
    {
        // Act
        Error error = SqlErrorMapper.Map(208, "Invalid object name 'x'.\nSecond line with details\r\nThird");

        // Assert
        Assert.Contains("Invalid object name 'x'.", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Second line", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Map_VeryLongMessage_IsCut()
    {
        // Act
        Error error = SqlErrorMapper.Map(8134, new string('x', 5000));

        // Assert
        Assert.True(error.Message.Length < 500);
        Assert.EndsWith("…", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Map_NullMessage_DoesNotThrow()
    {
        // Act
        Error error = SqlErrorMapper.Map(8134, null!);

        // Assert
        Assert.Equal(ErrorType.Validation, error.Type);
    }

    [Theory]
    [InlineData(-2, "DatabaseErrors.Timeout")]
    [InlineData(18456, "DatabaseErrors.Unavailable")]
    [InlineData(229, "DatabaseErrors.PermissionDenied")]
    [InlineData(102, "DatabaseErrors.QueryFailed")]
    public void Map_EachKind_UsesItsStableCode(int number, string code)
    {
        // Act
        Error error = SqlErrorMapper.Map(number, "x");

        // Assert
        Assert.Equal(code, error.Code);
    }
}
