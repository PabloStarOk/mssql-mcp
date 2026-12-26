using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Queries;

internal interface ISqlValidator
{
    /// <summary>
    /// Éxito solo si el texto es una única sentencia SELECT de solo lectura. No toca la base de datos.
    /// </summary>
    Result Validate(string? sql);
}
