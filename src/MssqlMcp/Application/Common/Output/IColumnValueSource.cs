namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// Una fila ya leída. Abstrae el SqlDataReader para que el formato se pruebe sin base de datos.
/// </summary>
internal interface IColumnValueSource
{
    /// <summary>
    /// null o DBNull.Value significan NULL de SQL Server.
    /// </summary>
    object? GetValue(int ordinal);
}
