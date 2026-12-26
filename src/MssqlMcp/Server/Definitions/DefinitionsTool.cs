using System.ComponentModel;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Definitions;
using MssqlMcp.Server.Common.Responses;
using MssqlMcp.Server.Databases;
using MssqlMcp.Server.Queries;
using MssqlMcp.Server.Tables;

namespace MssqlMcp.Server.Definitions;

/// <summary>
/// Adaptador delgado, igual que las demás herramientas: no atrapa excepciones ni contiene lógica de negocio.
/// </summary>
[McpServerToolType]
internal sealed class DefinitionsTool(DefinitionsService service, IOptions<McpConfiguration> configuration)
{
    [McpServerTool(
        Name = "get_definition",
        Title = "Obtener definición",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(DefinitionDto))]
    [Description("Devuelve el texto T-SQL de una vista, procedimiento almacenado, función o trigger. "
        + "Si el texto supera el límite de la respuesta se recorta y se avisa. Solo lectura: no ejecuta nada.")]
    public async Task<CallToolResult> GetAsync(
        [Description("Nombre exacto del esquema, por ejemplo 'dbo'.")]
        string schema,
        [Description("Nombre exacto de la vista, procedimiento, función o trigger.")]
        string name,
        [Description("Base de datos. Si se omite, la de la cadena de conexión.")]
        string? database = null,
        CancellationToken cancellationToken = default)
    {
        Result<DefinitionDto> definition = await service.GetAsync(
            database, schema, name, configuration.Value.MaxResponseBytes, cancellationToken);

        return definition.IsFailure ? ToolResponse.Failure(definition.Error) : ToolResponse.Definition(definition.Value);
    }
}
