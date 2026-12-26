using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Options;
using MssqlMcp.Infrastructure.Configuration;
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

        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();

        // El arranque espera esta comprobación: con un login que puede escribir, el servidor no llega a atender nada.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, StartupSqlConnectionChecker>());

        return services;
    }
}
