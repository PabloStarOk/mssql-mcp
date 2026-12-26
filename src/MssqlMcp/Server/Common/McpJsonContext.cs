using System.Text.Json.Serialization;

using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Definitions;
using MssqlMcp.Application.Tables;
using MssqlMcp.Server;
using MssqlMcp.Server.Common.Responses;

namespace MssqlMcp.Server.Common;

/// <summary>
/// Contexto generado en compilación: con NativeAOT el SDK no puede inspeccionar tipos por reflexión.
/// Hace falta para el tipo de retorno de las herramientas (CallToolResult), el esquema de salida y los parámetros.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CallToolResult))]
[JsonSerializable(typeof(TabularOutput))]
[JsonSerializable(typeof(ErrorOutput))]
[JsonSerializable(typeof(TableDescriptionDto))]
[JsonSerializable(typeof(DefinitionDto))]
internal sealed partial class McpJsonContext : JsonSerializerContext
{
}
