using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Definitions;

internal static class DefinitionErrors
{
    public static Error Required(string parameter)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(DefinitionErrors)}.{nameof(Required)}",
            $"El parámetro '{parameter}' es obligatorio.");
    }

    public static Error InvalidName(string parameter, int maxLength)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(DefinitionErrors)}.{nameof(InvalidName)}",
            $"El parámetro '{parameter}' no es válido: máximo {maxLength} caracteres y sin caracteres nulos.");
    }

    /// <summary>
    /// El mismo mensaje si no existe o si el login no la ve: no se revela cuál de las dos.
    /// </summary>
    public static Error NotFound(string schema, string name)
    {
        return new Error(
            ErrorType.NotFound,
            $"{nameof(DefinitionErrors)}.{nameof(NotFound)}",
            $"La vista, procedimiento, función o trigger '{schema}.{name}' no existe o el login no tiene acceso a ella.");
    }

    /// <summary>
    /// SQL Server devuelve el texto en NULL cuando el módulo se creó WITH ENCRYPTION o cuando falta el permiso VIEW DEFINITION.
    /// </summary>
    public static Error NotReadable(string schema, string name)
    {
        string message = $"La definición de '{schema}.{name}' no está disponible: el módulo está cifrado (WITH ENCRYPTION) "
            + "o el login no tiene el permiso VIEW DEFINITION.";

        return new Error(ErrorType.Forbidden, $"{nameof(DefinitionErrors)}.{nameof(NotReadable)}", message);
    }
}
