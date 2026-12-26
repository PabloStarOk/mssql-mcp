using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Queries;

/// <summary>
/// Los mensajes no repiten el texto SQL completo: solo la posición o el nombre del elemento rechazado.
/// </summary>
internal static class SqlValidationErrors
{
    public static readonly Error EmptyQuery = new Error(
        ErrorType.Validation,
        $"{nameof(SqlValidator)}.{nameof(EmptyQuery)}",
        "La consulta está vacía.");

    public static readonly Error MultipleStatements = new Error(
        ErrorType.Validation,
        $"{nameof(SqlValidator)}.{nameof(MultipleStatements)}",
        "Solo se permite una sentencia por consulta.");

    public static readonly Error NotASelect = new Error(
        ErrorType.Validation,
        $"{nameof(SqlValidator)}.{nameof(NotASelect)}",
        "Solo se permiten consultas SELECT (incluidas las que usan CTE).");

    public static readonly Error SelectInto = new Error(
        ErrorType.Validation,
        $"{nameof(SqlValidator)}.{nameof(SelectInto)}",
        "SELECT ... INTO no está permitido porque crea una tabla.");

    public static readonly Error NextValueFor = new Error(
        ErrorType.Validation,
        $"{nameof(SqlValidator)}.{nameof(NextValueFor)}",
        "NEXT VALUE FOR no está permitido porque avanza la secuencia y no se revierte.");

    public static Error Syntax(int line, int column, string detail)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(SqlValidator)}.{nameof(Syntax)}",
            $"Error de sintaxis en la línea {line}, columna {column}: {detail}");
    }

    public static Error ForbiddenFunction(string name)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(SqlValidator)}.{nameof(ForbiddenFunction)}",
            $"{name} no está permitido: accede a datos fuera del servidor o a archivos.");
    }

    public static Error SystemProcedure(string name)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(SqlValidator)}.{nameof(SystemProcedure)}",
            $"No se permite referenciar '{name}': los nombres que empiezan por sp_ o xp_ están reservados a procedimientos del sistema.");
    }

    public static Error LinkedServer(string name)
    {
        return new Error(
            ErrorType.Validation,
            $"{nameof(SqlValidator)}.{nameof(LinkedServer)}",
            $"No se permiten nombres de cuatro partes con servidor vinculado ('{name}').");
    }
}
