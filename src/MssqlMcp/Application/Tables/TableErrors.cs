using MssqlMcp.Application.Results;

namespace MssqlMcp.Application.Tables;

internal static class TableErrors
{
    public static Error InvalidFilter(string parameter, int maxLength)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(TableErrors)}.{nameof(InvalidFilter)}",
            $"El parámetro '{parameter}' no es válido: máximo {maxLength} caracteres y sin caracteres nulos.");
    }
}
