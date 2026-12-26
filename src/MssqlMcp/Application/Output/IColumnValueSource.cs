namespace MssqlMcp.Application.Output;

// Una fila ya leída. Abstrae el SqlDataReader para que el formato se pruebe sin base de datos.
internal interface IColumnValueSource
{
    // null o DBNull.Value significan NULL de SQL Server.
    object? GetValue(int ordinal);
}
