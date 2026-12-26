using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Infrastructure;
using MssqlMcp.Infrastructure.Queries;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Tests.Unit.Infrastructure;

public class DependencyInjectionTests
{
    private const string ValidConnectionString = "Server=127.0.0.1,1433;Database=SpikeDb;User Id=reader;Password=s3cret";

    [Fact]
    public void AddInfrastructure_EverySettingPresent_BindsEveryProperty()
    {
        // Arrange
        // Valores distintos de los predeterminados: si las propiedades pasaran a init, el binder las ignoraría en silencio.
        Dictionary<string, string?> settings = Settings(
            ("ConnectionString", ValidConnectionString),
            ("MaxResponseBytes", "2048"),
            ("MaxCellChars", "32"),
            ("TimeoutSeconds", "5"),
            ("LogLevel", "Warning"),
            ("RequireReadOnlyLogin", "false"),
            ("VerifyConnectionOnStartup", "false"));
        using ServiceProvider provider = BuildProvider(settings);

        // Act
        McpConfiguration configuration = provider.GetRequiredService<IOptions<McpConfiguration>>().Value;

        // Assert
        Assert.Equal(ValidConnectionString, configuration.ConnectionString);
        Assert.Equal(2048, configuration.MaxResponseBytes);
        Assert.Equal(32, configuration.MaxCellChars);
        Assert.Equal(5, configuration.TimeoutSeconds);
        Assert.Equal("Warning", configuration.LogLevel);
        Assert.False(configuration.RequireReadOnlyLogin);
        Assert.False(configuration.VerifyConnectionOnStartup);
    }

    [Fact]
    public void AddInfrastructure_OnlyTheConnectionString_UsesTheDefaults()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(Settings(("ConnectionString", ValidConnectionString)));

        // Act
        McpConfiguration configuration = provider.GetRequiredService<IOptions<McpConfiguration>>().Value;

        // Assert
        Assert.Equal(ushort.MaxValue, configuration.MaxResponseBytes);
        Assert.Equal(4000, configuration.MaxCellChars);
        Assert.Equal(30, configuration.TimeoutSeconds);
        Assert.Equal("Information", configuration.LogLevel);
        Assert.True(configuration.RequireReadOnlyLogin);
        Assert.True(configuration.VerifyConnectionOnStartup);
    }

    [Fact]
    public void AddInfrastructure_InvalidSetting_ThrowsOptionsValidationExceptionWhenResolved()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(
            Settings(("ConnectionString", ValidConnectionString), ("MaxResponseBytes", "10")));

        // Act
        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<McpConfiguration>>().Value);

        // Assert
        Assert.Contains("MssqlMcp:MaxResponseBytes", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_MissingConnectionString_ThrowsOptionsValidationExceptionWhenResolved()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(Settings());

        // Act
        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<McpConfiguration>>().Value);

        // Assert
        Assert.Contains("MssqlMcp:ConnectionString", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_NonBooleanRequireReadOnlyLogin_ThrowsInvalidOperationExceptionWhenResolved()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(
            Settings(("ConnectionString", ValidConnectionString), ("RequireReadOnlyLogin", "maybe")));

        // Act
        Exception exception = Assert.Throws<InvalidOperationException>(
            () => provider.GetRequiredService<IOptions<McpConfiguration>>().Value);

        // Assert
        Assert.Contains("MssqlMcp:RequireReadOnlyLogin", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_NonNumericSetting_ThrowsInvalidOperationExceptionWhenResolved()
    {
        // Arrange
        // El binder falla antes de validar: el servidor no arranca, y es el comportamiento buscado.
        using ServiceProvider provider = BuildProvider(
            Settings(("ConnectionString", ValidConnectionString), ("MaxResponseBytes", "abc")));

        // Act
        Exception exception = Assert.Throws<InvalidOperationException>(
            () => provider.GetRequiredService<IOptions<McpConfiguration>>().Value);

        // Assert
        Assert.Contains("MssqlMcp:MaxResponseBytes", exception.Message);
    }

    [Fact]
    public void AddInfrastructure_Always_RegistersTheConnectionFactoryAndTheStartupConnectionChecker()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(Settings(("ConnectionString", ValidConnectionString)));

        // Act
        ISqlConnectionFactory factory = provider.GetRequiredService<ISqlConnectionFactory>();
        IEnumerable<IHostedService> hostedServices = provider.GetServices<IHostedService>();

        // Assert
        Assert.IsType<SqlConnectionFactory>(factory);
        Assert.Contains(hostedServices, service => service is StartupSqlConnectionChecker);
    }

    #region Helpers

    private static Dictionary<string, string?> Settings(params (string Key, string Value)[] values)
    {
        return values.ToDictionary(
            value => $"{McpConfiguration.SectionName}:{value.Key}",
            value => (string?)value.Value);
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddLogging();
        services.AddInfrastructure();
        return services.BuildServiceProvider();
    }

    #endregion
}
