using System.Data.SqlTypes;
using System.Globalization;

namespace MssqlMcp.Application.Common.Output;

/// <summary>
/// Convierte el valor CLR de una celda en su representación de texto/JSON (tabla de tipos de la especificación).
/// Cada conversión usa InvariantCulture: con una cultura de coma decimal (es-CO), decimal y double saldrían como "1,5".
/// </summary>
internal static class CellFormatter
{
    public static FormattedCell Format(object? value, int maxChars)
    {
        return value switch
        {
            null or DBNull => FormattedCell.Null,
            UnsupportedValue unsupported => FormattedCell.OfString($"<tipo no soportado: {unsupported.TypeName}>"),
            bool flag => FormattedCell.OfBoolean(flag),
            byte or short or int => FormattedCell.OfNumber(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty),
            float single => FormatFloatingPoint(single.ToString("R", CultureInfo.InvariantCulture), float.IsFinite(single)),
            double number => FormatFloatingPoint(number.ToString("R", CultureInfo.InvariantCulture), double.IsFinite(number)),

            // bigint y decimal van como texto: un cliente JavaScript pierde precisión por encima de 2^53.
            long number => FormattedCell.OfString(number.ToString(CultureInfo.InvariantCulture)),
            decimal number => FormattedCell.OfString(number.ToString(CultureInfo.InvariantCulture)),
            SqlDecimal number => FormattedCell.OfString(number.ToString()),
            DateOnly date => FormattedCell.OfString(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            TimeOnly time => FormattedCell.OfString(time.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture)),
            DateTime dateTime => FormattedCell.OfString(dateTime.ToString("O", CultureInfo.InvariantCulture)),
            DateTimeOffset dateTimeOffset => FormattedCell.OfString(dateTimeOffset.ToString("O", CultureInfo.InvariantCulture)),
            Guid guid => FormattedCell.OfString(guid.ToString("D", CultureInfo.InvariantCulture)),
            string text => FormattedCell.OfString(TruncateText(text, maxChars)),
            byte[] bytes => FormattedCell.OfString(FormatBinary(bytes, maxChars)),
            IFormattable formattable => FormattedCell.OfString(
                TruncateText(formattable.ToString(null, CultureInfo.InvariantCulture), maxChars)),
            _ => FormattedCell.OfString(TruncateText(value.ToString() ?? string.Empty, maxChars)),
        };
    }

    /// <summary>
    /// SQL Server no produce NaN ni infinitos, pero un número JSON no puede representarlos: se envían como texto.
    /// </summary>
    private static FormattedCell FormatFloatingPoint(string text, bool isFinite)
    {
        return isFinite ? FormattedCell.OfNumber(text) : FormattedCell.OfString(text);
    }

    private static string TruncateText(string text, int maxChars)
    {
        if (text.Length <= maxChars)
        {
            return text;
        }

        int length = maxChars;

        // No partir un par sustituto (emoji, caracteres fuera del plano básico): quedaría texto inválido.
        if (length > 0 && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return $"{text[..length]}…[truncado: {text.Length} caracteres en total]";
    }

    private static string FormatBinary(byte[] bytes, int maxChars)
    {
        // Cada byte son dos caracteres hexadecimales: el límite de celda cuenta caracteres, igual que en el texto.
        int maxBytes = Math.Max(maxChars / 2, 0);
        if (bytes.Length <= maxBytes)
        {
            return "0x" + Convert.ToHexString(bytes);
        }

        return $"0x{Convert.ToHexString(bytes.AsSpan(0, maxBytes))}…[truncado: {bytes.Length} bytes en total]";
    }
}
