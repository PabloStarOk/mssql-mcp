using MssqlMcp.Application.Results;

namespace MssqlMcp.Server;

internal static class ToolErrors
{
    // Sin el mensaje de la excepción: puede contener rutas, nombres de servidor o fragmentos de la consulta.
    public static readonly Error Unexpected = new Error(
        ErrorType.Unexpected,
        $"{nameof(ToolExceptionHandler)}.{nameof(Unexpected)}",
        "Ocurrió un error inesperado en el servidor. El detalle quedó en el log del servidor.");

    // El SDK no pudo convertir los argumentos al tipo del parámetro (por ejemplo "yes" para un bool): es un error del cliente.
    public static readonly Error InvalidArguments = new Error(
        ErrorType.Validation,
        $"{nameof(ToolExceptionHandler)}.{nameof(InvalidArguments)}",
        "Los argumentos no tienen el formato esperado: revisa el tipo de cada parámetro en el esquema de entrada de la herramienta.");

    public static readonly Error TimedOut = new Error(
        ErrorType.Timeout,
        $"{nameof(ToolExceptionHandler)}.{nameof(TimedOut)}",
        "La operación se interrumpió por tiempo de espera.");
}
