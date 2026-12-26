using Microsoft.Extensions.DependencyInjection;

using MssqlMcp.Server.Common;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Definitions;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Server;

internal static class DependencyInjection
{
    public static IServiceCollection AddServer(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ToolExceptionHandler>();

        services
            .AddMcpServer()
            .WithStdioServerTransport()

            // Un solo filtro envuelve todas las llamadas a herramientas: ninguna herramienta atrapa excepciones por su cuenta.
            .WithRequestFilters(filters => filters.AddCallToolFilter(next => (request, cancellationToken) =>
                request.Services!.GetRequiredService<ToolExceptionHandler>().RunAsync(
                    () => next(request, cancellationToken),
                    request.Params?.Name,
                    cancellationToken)))
            .WithTools<DatabasesTool>(McpJsonContext.Default.Options)
            .WithTools<TablesTool>(McpJsonContext.Default.Options)
            .WithTools<DefinitionsTool>(McpJsonContext.Default.Options)
            .WithTools<QueryTool>(McpJsonContext.Default.Options);

        return services;
    }
}
