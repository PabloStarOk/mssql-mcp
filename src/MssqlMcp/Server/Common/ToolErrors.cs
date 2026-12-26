using MssqlMcp.Application.Common.Results;
using MssqlMcp.Server;

namespace MssqlMcp.Server.Common;

internal static class ToolErrors
{
    /// <summary>
    /// Sin el mensaje de la excepción: puede contener rutas, nombres de servidor o fragmentos de la consulta.
    /// </summary>
    public static readonly Error Unexpected = new Error(
        ErrorType.Unexpected,
        $"{nameof(ToolExceptionHandler)}.{nameof(Unexpected)}",
        "Ocurrió un error inesperado en el servidor. El detalle quedó en el log del servidor.");

    /// <summary>
    /// El SDK no pudo enlazar los argumentos con los parámetros (tipo distinto, por ejemplo "yes" para un bool, o falta uno obligatorio).
    /// Es un error del cliente.
    /// </summary>
    public static readonly Error InvalidArguments = new Error(
        ErrorType.Validation,
        $"{nameof(ToolExceptionHandler)}.{nameof(InvalidArguments)}",
        "Los argumentos no son válidos: falta un parámetro obligatorio o alguno tiene un tipo distinto. Revisa el esquema de entrada de la herramienta.");

    public static readonly Error TimedOut = new Error(
        ErrorType.Timeout,
        $"{nameof(ToolExceptionHandler)}.{nameof(TimedOut)}",
        "La operación se interrumpió por tiempo de espera.");
}
