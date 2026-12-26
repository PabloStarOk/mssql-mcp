using Microsoft.Extensions.DependencyInjection;

using MssqlMcp.Application.Databases;
using MssqlMcp.Application.Definitions;
using MssqlMcp.Application.Queries;
using MssqlMcp.Application.Tables;
using MssqlMcp.Application.Validation;

namespace MssqlMcp.Application;

internal static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Sin estado y seguro entre hilos (crea un analizador por llamada): una sola instancia.
        services.AddSingleton<ISqlValidator, SqlValidator>();

        services.AddSingleton<DatabasesService>();
        services.AddSingleton<TablesService>();
        services.AddSingleton<DefinitionsService>();
        services.AddSingleton<QueriesService>();

        return services;
    }
}
