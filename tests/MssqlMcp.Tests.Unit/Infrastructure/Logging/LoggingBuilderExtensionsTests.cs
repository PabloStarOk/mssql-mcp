using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MssqlMcp.Infrastructure.Logging;

namespace MssqlMcp.Tests.Unit.Infrastructure.Logging;

public class LoggingBuilderExtensionsTests
{
    [Theory]
    [InlineData("Trace", LogLevel.Trace)]
    [InlineData("warning", LogLevel.Warning)]
    [InlineData("Critical", LogLevel.Critical)]
    public void AddJsonLogging_ConfiguredLogLevel_SetsTheMinimumLevel(string configured, LogLevel expected)
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(configured);

        // Act
        LoggerFilterOptions filter = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value;

        // Assert
        Assert.Equal(expected, filter.MinLevel);
    }

    [Fact]
    public void AddJsonLogging_CategoryRulesFromTheLoggingSection_AreRemoved()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider("Error", rules: true);

        // Act
        LoggerFilterOptions filter = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value;

        // Assert
        Assert.Empty(filter.Rules);
    }

    [Fact]
    public void AddJsonLogging_NoConfiguredLevelAndCategoryRules_UsesInformationAndRemovesTheRules()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(null, rules: true);

        // Act
        LoggerFilterOptions filter = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value;

        // Assert
        Assert.Equal(LogLevel.Information, filter.MinLevel);
        Assert.Empty(filter.Rules);
    }

    [Fact]
    public void AddJsonLogging_NoConfiguredLevel_UsesInformation()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(null);

        // Act
        LoggerFilterOptions filter = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value;

        // Assert
        Assert.Equal(LogLevel.Information, filter.MinLevel);
    }

    [Fact]
    public void AddJsonLogging_InvalidLevel_IsIgnoredBecauseTheValidatorStopsTheStartup()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider("verbose");

        // Act
        LoggerFilterOptions filter = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value;

        // Assert
        Assert.Equal(LogLevel.Information, filter.MinLevel);
    }

    [Fact]
    public void AddJsonLogging_Always_RegistersTheJsonFormatterAndTimeProvider()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider(null);

        // Act
        IEnumerable<Microsoft.Extensions.Logging.Console.ConsoleFormatter> formatters =
            provider.GetServices<Microsoft.Extensions.Logging.Console.ConsoleFormatter>();

        // Assert
        Assert.Contains(formatters, formatter => formatter is JsonLogFormatter);
        Assert.NotNull(provider.GetService<TimeProvider>());
    }

    #region Helpers

    private static ServiceProvider BuildProvider(string? logLevel, bool rules = false)
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        if (logLevel is not null)
        {
            settings["MssqlMcp:LogLevel"] = logLevel;
        }

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(configuration);
        if (rules)
        {
            services.Configure<LoggerFilterOptions>(
                options => options.Rules.Add(new LoggerFilterRule(null, null, LogLevel.Trace, null)));
        }

        services.AddLogging(builder => builder.AddJsonLogging());
        return services.BuildServiceProvider();
    }

    #endregion
}
