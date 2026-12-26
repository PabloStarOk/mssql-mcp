using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using MssqlMcp.Application;
using MssqlMcp.Infrastructure;
using MssqlMcp.Server;
using MssqlMcp.Server.Common;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Tests.Unit.Server;

public class DependencyInjectionTests
{
    private const string ValidConnectionString = "Server=127.0.0.1,1433;Database=SpikeDb;User Id=reader;Password=s3cret";

    [Fact]
    public void AddServer_WithTheOtherLayers_ResolvesTheExceptionHandlerAndEveryTool()
    {
        // Arrange
        // Sin AddJsonLogging a propósito: las herramientas no deben depender de registros que hace el log.
        using ServiceProvider provider = BuildProvider();

        // Act
        ToolExceptionHandler handler = provider.GetRequiredService<ToolExceptionHandler>();
        DatabasesTool tool = ActivatorUtilities.CreateInstance<DatabasesTool>(provider);
        TablesTool tables = ActivatorUtilities.CreateInstance<TablesTool>(provider);

        // Assert
        Assert.NotNull(handler);
        Assert.NotNull(tool);
        Assert.NotNull(tables);
        Assert.NotNull(ActivatorUtilities.CreateInstance<DefinitionsTool>(provider));
        Assert.NotNull(ActivatorUtilities.CreateInstance<QueryTool>(provider));
    }

    [Fact]
    public void AddServer_Always_RegistersTheExceptionHandlerAsASingleton()
    {
        // Arrange
        using ServiceProvider provider = BuildProvider();

        // Act
        ToolExceptionHandler first = provider.GetRequiredService<ToolExceptionHandler>();
        ToolExceptionHandler second = provider.GetRequiredService<ToolExceptionHandler>();

        // Assert
        Assert.Same(first, second);
    }

    #region Helpers

    private static ServiceProvider BuildProvider()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["MssqlMcp:ConnectionString"] = ValidConnectionString })
            .Build();
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure();
        services.AddServer();
        return services.BuildServiceProvider();
    }

    #endregion
}
