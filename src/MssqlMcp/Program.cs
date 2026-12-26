using Microsoft.Extensions.Hosting;

using MssqlMcp.Application;
using MssqlMcp.Infrastructure;
using MssqlMcp.Infrastructure.Logging;
using MssqlMcp.Server;
using MssqlMcp.Server.Common;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddJsonLogging();

builder.Services.AddApplication();

builder.Services.AddInfrastructure();

builder.Services.AddServer();

await builder.Build().RunAsync();
