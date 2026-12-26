using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using MssqlMcp.Application;
using MssqlMcp.Infrastructure;
using MssqlMcp.Infrastructure.Logging;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddJsonLogging();

builder.Services.AddApplication();

builder.Services.AddInfrastructure();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport();

await builder.Build().RunAsync();
