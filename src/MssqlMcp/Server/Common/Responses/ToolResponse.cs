using System.Buffers;
using System.Text;
using System.Text.Json;

using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Definitions;
using MssqlMcp.Application.Tables;

namespace MssqlMcp.Server.Common.Responses;

/// <summary>
/// Convierte el resultado de un servicio en la respuesta MCP: texto para el modelo (línea de resumen + CSV) y
/// structuredContent con los tipos. Es lo único que sabe cómo se ve una respuesta; las herramientas no la construyen.
/// </summary>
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

    /// <summary>
    /// La descripción de una tabla no es una tabla de filas: el texto lleva una sección por tema (cada una en CSV, que
    /// gasta pocos tokens) y structuredContent lleva el mismo contenido tipado, tal como lo define el DTO.
    /// </summary>
    public static CallToolResult Description(TableDescriptionDto description)
    {
        ArgumentNullException.ThrowIfNull(description);

        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = DescribeAsText(description) }],
            StructuredContent = JsonSerializer.SerializeToElement(description, McpJsonContext.Default.TableDescriptionDto),
        };
    }

    /// <summary>
    /// El texto del módulo va tal cual tras una línea de resumen; el recorte se avisa en el texto y en structuredContent.
    /// </summary>
    public static CallToolResult Definition(DefinitionDto definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        string summary = $"{definition.Type.ToLowerInvariant()}: {definition.Schema}.{definition.Name}, "
            + $"truncated: {(definition.Truncated ? "true" : "false")}, chars: {definition.TotalChars}\n";
        string notice = definition.Truncated
            ? $"\n…[truncado: se muestran {definition.Definition.Length} de {definition.TotalChars} caracteres]"
            : string.Empty;

        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = summary + definition.Definition + notice }],
            StructuredContent = JsonSerializer.SerializeToElement(definition, McpJsonContext.Default.DefinitionDto),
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

    private static string DescribeAsText(TableDescriptionDto description)
    {
        StringBuilder text = new StringBuilder();
        text.Append(description.Type.ToLowerInvariant()).Append(": ").Append(description.Schema).Append('.').Append(description.Name).Append('\n');

        text.Append("columns:\n");
        CsvWriter.AppendRecord(text, ["name", "type", "nullable", "default", "identity", "computed"]);
        foreach (ColumnDto column in description.Columns)
        {
            CsvWriter.AppendRecord(
                text,
                [column.Name, column.Type, Flag(column.Nullable), column.Default, Flag(column.Identity), column.Computed]);
        }

        text.Append("primaryKey: ");
        text.Append(description.PrimaryKey is null ? "none" : $"{description.PrimaryKey.Name} ({string.Join(", ", description.PrimaryKey.Columns)})");
        text.Append('\n');

        if (description.ForeignKeys.Count == 0)
        {
            text.Append("foreignKeys: none\n");
        }
        else
        {
            text.Append("foreignKeys:\n");
            CsvWriter.AppendRecord(text, ["name", "columns", "references", "onDelete", "onUpdate"]);
            foreach (ForeignKeyDto key in description.ForeignKeys)
            {
                string references = $"{key.ReferencedSchema}.{key.ReferencedTable} ({string.Join(", ", key.ReferencedColumns)})";
                CsvWriter.AppendRecord(text, [key.Name, string.Join(", ", key.Columns), references, key.OnDelete, key.OnUpdate]);
            }
        }

        if (description.Indexes.Count == 0)
        {
            text.Append("indexes: none\n");
        }
        else
        {
            text.Append("indexes:\n");
            CsvWriter.AppendRecord(text, ["name", "type", "unique", "primaryKey", "columns", "included", "filter"]);
            foreach (IndexDto index in description.Indexes)
            {
                CsvWriter.AppendRecord(
                    text,
                    [
                        index.Name,
                        index.Type,
                        Flag(index.Unique),
                        Flag(index.PrimaryKey),
                        string.Join(", ", index.Columns),
                        index.IncludedColumns.Count == 0 ? null : string.Join(", ", index.IncludedColumns),
                        index.Filter,
                    ]);
            }
        }

        return text.ToString();
    }

    private static string Flag(bool value)
    {
        return value ? "true" : "false";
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
