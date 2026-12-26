using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using MssqlMcp.Infrastructure;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

// Stdout es el canal del protocolo MCP: todos los logs van a stderr.
builder.Logging.ClearProviders();

builder.Logging.AddConsole(static consoleOptions => consoleOptions.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddInfrastructure();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport();

await builder.Build().RunAsync();
