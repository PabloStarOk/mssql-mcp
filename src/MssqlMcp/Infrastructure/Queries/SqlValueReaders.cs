using Microsoft.Data.SqlClient;

using MssqlMcp.Application.Common.Output;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Infrastructure.Queries;

/// <summary>
/// Lee cada celda con el tipo CLR más cercano al de SQL Server para no perder precisión (tabla de tipos de la especificación).
/// El nombre del tipo viene de SqlDataReader.GetDataTypeName. Lo que no se sabe leer (geography, geometry, hierarchyid...)
/// se entrega como UnsupportedValue: el resto de la fila sigue siendo útil.
/// </summary>
internal static class SqlValueReaders
{
    /// <summary>
    /// Los tipos CLR (geography, hierarchyid) llegan calificados con la base de datos y el esquema ("SpikeDb.sys.geography"):
    /// para el modelo basta el último segmento.
    /// </summary>
    public static string SimplifyTypeName(string typeName)
    {
        int lastDot = typeName.LastIndexOf('.');
        return lastDot < 0 ? typeName : typeName[(lastDot + 1)..];
    }

    public static Func<SqlDataReader, int, object?> For(string typeName)
    {
        return typeName.ToLowerInvariant() switch
        {
            "bit" => (reader, ordinal) => reader.GetBoolean(ordinal),
            "tinyint" => (reader, ordinal) => reader.GetByte(ordinal),
            "smallint" => (reader, ordinal) => reader.GetInt16(ordinal),
            "int" => (reader, ordinal) => reader.GetInt32(ordinal),
            "bigint" => (reader, ordinal) => reader.GetInt64(ordinal),
            "real" => (reader, ordinal) => reader.GetFloat(ordinal),
            "float" => (reader, ordinal) => reader.GetDouble(ordinal),

            // decimal(38) no cabe en System.Decimal: SqlDecimal conserva los 38 dígitos.
            "decimal" or "numeric" => (reader, ordinal) => reader.GetSqlDecimal(ordinal),
            "money" or "smallmoney" => (reader, ordinal) => reader.GetDecimal(ordinal),
            "date" => (reader, ordinal) => DateOnly.FromDateTime(reader.GetDateTime(ordinal)),
            "time" => (reader, ordinal) => TimeOnly.FromTimeSpan(reader.GetTimeSpan(ordinal)),
            "datetime" or "smalldatetime" or "datetime2" => (reader, ordinal) => reader.GetDateTime(ordinal),
            "datetimeoffset" => (reader, ordinal) => reader.GetDateTimeOffset(ordinal),
            "uniqueidentifier" => (reader, ordinal) => reader.GetGuid(ordinal),
            "char" or "varchar" or "nchar" or "nvarchar" or "text" or "ntext" => (reader, ordinal) => reader.GetString(ordinal),
            "xml" => (reader, ordinal) => reader.GetString(ordinal),
            "binary" or "varbinary" or "image" or "timestamp" => (reader, ordinal) => reader.GetSqlBinary(ordinal).Value,

            // El valor ya llega con el tipo CLR de su tipo interno (int, nvarchar, datetime2...).
            "sql_variant" => (reader, ordinal) => reader.GetValue(ordinal),
            _ => (_, _) => new UnsupportedValue(typeName),
        };
    }
}
