using System.Globalization;

namespace MssqlMcp.Application.Tables;

/// <summary>
/// Escribe el tipo de una columna como en T-SQL a partir de lo que informa sys.columns.
/// </summary>
internal static class SqlTypeName
{
    private const int FloatDefaultPrecision = 53;

    public static string Format(string typeName, int maxLength, int precision, int scale)
    {
        return typeName switch
        {
            "char" or "varchar" or "binary" or "varbinary" => WithLength(typeName, maxLength),

            // sys.columns.max_length cuenta bytes: en los tipos Unicode son dos por carácter.
            "nchar" or "nvarchar" => WithLength(typeName, maxLength < 0 ? maxLength : maxLength / 2),
            "decimal" or "numeric" => string.Create(CultureInfo.InvariantCulture, $"{typeName}({precision},{scale})"),
            "datetime2" or "datetimeoffset" or "time" => string.Create(CultureInfo.InvariantCulture, $"{typeName}({scale})"),
            "float" when precision != FloatDefaultPrecision => string.Create(CultureInfo.InvariantCulture, $"float({precision})"),
            _ => typeName,
        };
    }

    private static string WithLength(string typeName, int length)
    {
        return length < 0 ? $"{typeName}(max)" : string.Create(CultureInfo.InvariantCulture, $"{typeName}({length})");
    }
}
