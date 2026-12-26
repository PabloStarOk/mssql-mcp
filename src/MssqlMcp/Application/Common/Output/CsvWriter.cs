using System.Buffers;
using System.Text;

namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// CSV según RFC 4180: separador coma, comillas cuando hace falta, "" para escapar y \r\n al final de cada registro.
/// NULL es un campo vacío sin comillas; una cadena vacía es "" para poder distinguirlos.
/// </summary>
internal static class CsvWriter
{
    public const string LineEnd = "\r\n";

    private static readonly SearchValues<char> CharactersThatNeedQuotes = SearchValues.Create(",\"\r\n");

    public static void AppendRecord(StringBuilder builder, IEnumerable<string?> fields)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(fields);

        bool first = true;
        foreach (string? field in fields)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            AppendField(builder, field);
        }

        builder.Append(LineEnd);
    }

    private static void AppendField(StringBuilder builder, string? field)
    {
        if (field is null)
        {
            return;
        }

        if (field.Length == 0 || NeedsQuotes(field))
        {
            builder.Append('"').Append(field.Replace("\"", "\"\"", StringComparison.Ordinal)).Append('"');
            return;
        }

        builder.Append(field);
    }

    private static bool NeedsQuotes(string field)
    {
        return field.AsSpan().ContainsAny(CharactersThatNeedQuotes);
    }
}
