using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Queries;
using MssqlMcp.Infrastructure.Configuration;
using MssqlMcp.Infrastructure.Queries;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Infrastructure;

internal static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddOptions<McpConfiguration>()
            .BindConfiguration(McpConfiguration.SectionName)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<McpConfiguration>, McpConfigurationValidator>();

        // El reloj de la plataforma: lo usan el log y las herramientas (tiempos transcurridos); en las pruebas se sustituye.
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<ISchemaReader, SchemaReader>();
        services.AddSingleton<IQueryExecutor, QueryExecutor>();
        services.AddSingleton<IExceptionMapper, SqlExceptionMapper>();

        // El arranque espera esta comprobación: con un login que puede escribir, el servidor no llega a atender nada.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, StartupSqlConnectionChecker>());

        return services;
    }
}
