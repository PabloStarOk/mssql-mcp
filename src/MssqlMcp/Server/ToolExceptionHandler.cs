using System.Text.Json;

using Microsoft.Extensions.Logging;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Results;
using MssqlMcp.Server.Responses;

namespace MssqlMcp.Server;

// Único lugar donde se atrapan las excepciones de las herramientas: ninguna lleva su propio try/catch.
// Se engancha con un filtro de tools/call (ver DependencyInjection), de modo que cubre también las herramientas futuras.
internal sealed partial class ToolExceptionHandler(IEnumerable<IExceptionMapper> mappers, ILogger<ToolExceptionHandler> logger)
{
    private readonly IReadOnlyList<IExceptionMapper> _mappers = mappers.ToList();

    public async ValueTask<CallToolResult> RunAsync(
        Func<ValueTask<CallToolResult>> call,
        string? toolName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);

        string tool = toolName ?? "(desconocida)";

        try
        {
            return await call();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // El cliente canceló la petición: no se responde con un error, se deja que el SDK la cierre.
            LogCancelled(tool);
            throw;
        }
        catch (OperationCanceledException exception)
        {
            // Una cancelación que no viene del cliente es una interrupción por tiempo de espera.
            LogFailed(tool, ToolErrors.TimedOut.Code, exception);
            return ToolResponse.Failure(ToolErrors.TimedOut);
        }
        catch (McpProtocolException)
        {
            // Errores del protocolo (herramienta desconocida, parámetros inválidos): son del SDK, que los responde
            // como errores JSON-RPC. Convertirlos en un resultado de la herramienta le ocultaría al modelo el motivo.
            throw;
        }
        catch (JsonException exception)
        {
            // Argumentos con un tipo que no corresponde al parámetro: el detalle (ruta y tipo) solo va al log.
            LogFailed(tool, ToolErrors.InvalidArguments.Code, exception);
            return ToolResponse.Failure(ToolErrors.InvalidArguments);
        }
        catch (Exception exception)
        {
            return HandleFailure(tool, exception);
        }
    }

    private CallToolResult HandleFailure(string tool, Exception exception)
    {
        foreach (IExceptionMapper mapper in _mappers)
        {
            if (mapper.TryMap(exception, out Error mapped))
            {
                LogFailed(tool, mapped.Code, exception);
                return ToolResponse.Failure(mapped);
            }
        }

        LogUnexpected(tool, ToolErrors.Unexpected.Code, exception);
        return ToolResponse.Failure(ToolErrors.Unexpected);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "La herramienta {Tool} se canceló por petición del cliente.")]
    private partial void LogCancelled(string tool);

    [LoggerMessage(Level = LogLevel.Warning, Message = "La herramienta {Tool} falló con {ErrorCode}.")]
    private partial void LogFailed(string tool, string errorCode, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "La herramienta {Tool} falló con una excepción no prevista ({ErrorCode}).")]
    private partial void LogUnexpected(string tool, string errorCode, Exception exception);
}
