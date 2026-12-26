using MssqlMcp.Application.Results;

namespace MssqlMcp.Server;

internal static class ToolErrors
{
    // Sin el mensaje de la excepción: puede contener rutas, nombres de servidor o fragmentos de la consulta.
    public static readonly Error Unexpected = new Error(
        ErrorType.Unexpected,
        $"{nameof(ToolExceptionHandler)}.{nameof(Unexpected)}",
        "Ocurrió un error inesperado en el servidor. El detalle quedó en el log del servidor.");

    // El SDK no pudo enlazar los argumentos con los parámetros (tipo distinto, por ejemplo "yes" para un bool, o falta uno obligatorio).
    // Es un error del cliente.
    public static readonly Error InvalidArguments = new Error(
        ErrorType.Validation,
        $"{nameof(ToolExceptionHandler)}.{nameof(InvalidArguments)}",
        "Los argumentos no son válidos: falta un parámetro obligatorio o alguno tiene un tipo distinto. Revisa el esquema de entrada de la herramienta.");

    public static readonly Error TimedOut = new Error(
        ErrorType.Timeout,
        $"{nameof(ToolExceptionHandler)}.{nameof(TimedOut)}",
        "La operación se interrumpió por tiempo de espera.");
}
