using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Tables;

internal static class TableErrors
{
    public static Error Required(string parameter)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(TableErrors)}.{nameof(Required)}",
            $"El parámetro '{parameter}' es obligatorio.");
    }

    /// <summary>
    /// El mismo mensaje si no existe o si el login no la ve: no se revela cuál de las dos.
    /// </summary>
    public static Error NotFound(string schema, string table)
    {
        return new Error(
            ErrorType.NotFound,
            $"{nameof(TableErrors)}.{nameof(NotFound)}",
            $"La tabla o vista '{schema}.{table}' no existe o el login no tiene acceso a ella.");
    }

    public static Error InvalidFilter(string parameter, int maxLength)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(TableErrors)}.{nameof(InvalidFilter)}",
            $"El parámetro '{parameter}' no es válido: máximo {maxLength} caracteres y sin caracteres nulos.");
    }
}
