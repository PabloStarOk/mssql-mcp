using System.Buffers;
using System.Text.Json;

using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Output;
using MssqlMcp.Application.Results;

namespace MssqlMcp.Server.Responses;

// Convierte el resultado de un servicio en la respuesta MCP: texto para el modelo (línea de resumen + CSV) y
// structuredContent con los tipos. Es lo único que sabe cómo se ve una respuesta; las herramientas no la construyen.
internal static class ToolResponse
{
    public static CallToolResult Table(ResultSet result, long elapsedMs)
    {
        ArgumentNullException.ThrowIfNull(result);

        string summary = $"rows: {result.RowCount}, truncated: {(result.Truncated ? "true" : "false")}, elapsedMs: {elapsedMs}";

        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = summary + "\n" + result.Csv }],
            StructuredContent = WriteTable(result, elapsedMs),
        };
    }

    public static CallToolResult Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = $"{error.Code}: {error.Message}" }],
            StructuredContent = WriteError(error),
        };
    }

    private static JsonElement WriteError(Error error)
    {
        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>(256);
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("code", error.Code);
            writer.WriteString("message", error.Message);
            writer.WriteEndObject();
        }

        return JsonElement.Parse(buffer.WrittenSpan);
    }

    private static JsonElement WriteTable(ResultSet result, long elapsedMs)
    {
        ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>(1024);
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();

            writer.WriteStartArray("columns");
            foreach (ColumnInfo column in result.Columns)
            {
                writer.WriteStartObject();
                writer.WriteString("name", column.Name);
                writer.WriteString("type", column.Type);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();

            writer.WriteStartArray("rows");
            foreach (IReadOnlyList<FormattedCell> row in result.Rows)
            {
                writer.WriteStartArray();
                foreach (FormattedCell cell in row)
                {
                    WriteCell(writer, cell);
                }

                writer.WriteEndArray();
            }

            writer.WriteEndArray();

            writer.WriteNumber("rowCount", result.RowCount);
            writer.WriteBoolean("truncated", result.Truncated);
            writer.WriteNumber("elapsedMs", elapsedMs);
            writer.WriteEndObject();
        }

        return JsonElement.Parse(buffer.WrittenSpan);
    }

    private static void WriteCell(Utf8JsonWriter writer, FormattedCell cell)
    {
        switch (cell.Kind)
        {
            case CellKind.Null:
                writer.WriteNullValue();
                break;
            case CellKind.Boolean:
                writer.WriteBooleanValue(cell.Text == "true");
                break;

            // El texto de un número ya viene en formato JSON válido (lo produce CellFormatter con InvariantCulture).
            case CellKind.Number:
                writer.WriteRawValue(cell.Text!);
                break;
            default:
                writer.WriteStringValue(cell.Text);
                break;
        }
    }
}
