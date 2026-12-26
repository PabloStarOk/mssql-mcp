using MssqlMcp.Application.Results;

namespace MssqlMcp.Application.Validation;

internal interface ISqlValidator
{
    // Éxito solo si el texto es una única sentencia SELECT de solo lectura. No toca la base de datos.
    Result Validate(string? sql);
}
