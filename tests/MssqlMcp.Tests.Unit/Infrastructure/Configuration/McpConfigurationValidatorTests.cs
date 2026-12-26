using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Infrastructure.Configuration;

namespace MssqlMcp.Tests.Unit.Infrastructure.Configuration;

public class McpConfigurationValidatorTests
{
    private const string ValidConnectionString = "Server=127.0.0.1,1433;Database=SpikeDb;User Id=reader;Password=s3cret";

    private readonly McpConfigurationValidator _validator = new McpConfigurationValidator();

    [Fact]
    public void Validate_ValidConfiguration_Succeeds()
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration();

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingConnectionString_Fails(string connectionString)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { ConnectionString = connectionString };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        Assert.True(result.Failed);
        string failure = Assert.Single(result.Failures);
        Assert.Contains("MssqlMcp:ConnectionString", failure);
    }

    [Theory]
    [InlineData("not a connection string")] // sin pares clave=valor
    [InlineData("Database=SpikeDb;Password=s3cret")] // sin servidor
    [InlineData("Server=x;Password=s3cret;UnknownKeyword=1")] // palabra clave desconocida
    public void Validate_InvalidConnectionString_FailsWithoutLeakingIt(string connectionString)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { ConnectionString = connectionString };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        Assert.True(result.Failed);
        string failure = Assert.Single(result.Failures);
        Assert.DoesNotContain("s3cret", failure);
        Assert.DoesNotContain(connectionString, failure);
    }

    [Theory]
    [InlineData(1023)] // el mínimo es 1024
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_MaxResponseBytesBelowTheMinimum_Fails(int value)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { MaxResponseBytes = value };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        string failure = Assert.Single(result.Failures!);
        Assert.Contains("MssqlMcp:MaxResponseBytes", failure);
    }

    [Theory]
    [InlineData(15)] // el mínimo es 16
    [InlineData(0)]
    public void Validate_MaxCellCharsBelowTheMinimum_Fails(int value)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { MaxCellChars = value };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        string failure = Assert.Single(result.Failures!);
        Assert.Contains("MssqlMcp:MaxCellChars", failure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3601)]
    public void Validate_TimeoutOutsideTheRange_Fails(int value)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { TimeoutSeconds = value };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        string failure = Assert.Single(result.Failures!);
        Assert.Contains("MssqlMcp:TimeoutSeconds", failure);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3600)]
    public void Validate_TimeoutAtTheLimits_Succeeds(int value)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { TimeoutSeconds = value };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("verbose")] // nombre inexistente
    [InlineData("3")] // el binder aceptaría números
    [InlineData("None")] // apagar el log por completo no está permitido
    [InlineData("Debug,Error")] // una lista no es un nivel
    [InlineData("")]
    public void Validate_InvalidLogLevel_Fails(string logLevel)
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with { LogLevel = logLevel };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        string failure = Assert.Single(result.Failures!);
        Assert.Contains("MssqlMcp:LogLevel", failure);
    }

    [Fact]
    public void Validate_SeveralInvalidValues_ReportsEveryFailure()
    {
        // Arrange
        McpConfiguration configuration = ValidConfiguration() with
        {
            ConnectionString = string.Empty,
            MaxResponseBytes = 1,
            TimeoutSeconds = 0,
        };

        // Act
        ValidateOptionsResult result = _validator.Validate(null, configuration);

        // Assert
        Assert.Equal(3, result.Failures!.Count());
    }

    [Fact]
    public void Validate_NullConfiguration_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => _validator.Validate(null, null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    #region Helpers

    private static McpConfiguration ValidConfiguration()
    {
        return new McpConfiguration { ConnectionString = ValidConnectionString };
    }

    #endregion
}
