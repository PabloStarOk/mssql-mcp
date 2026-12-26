using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Options;
using MssqlMcp.Infrastructure.Configuration;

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

        return services;
    }
}
