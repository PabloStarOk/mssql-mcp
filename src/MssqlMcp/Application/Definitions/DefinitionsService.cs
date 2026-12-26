using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;

namespace MssqlMcp.Application.Definitions;

internal sealed class DefinitionsService(ISchemaReader schemaReader)
{
    public async Task<Result<DefinitionDto>> GetAsync(
        string? database,
        string? schema,
        string? name,
        int maxBytes,
        CancellationToken cancellationToken = default)
    {
        string? schemaName = Identifiers.Normalize(schema);
        string? objectName = Identifiers.Normalize(name);

        if (schemaName is null)
        {
            return DefinitionErrors.Required("schema");
        }

        if (objectName is null)
        {
            return DefinitionErrors.Required("name");
        }

        if (!Identifiers.IsValid(schemaName, Identifiers.MaxLength))
        {
            return DefinitionErrors.InvalidName("schema", Identifiers.MaxLength);
        }

        if (!Identifiers.IsValid(objectName, Identifiers.MaxLength))
        {
            return DefinitionErrors.InvalidName("name", Identifiers.MaxLength);
        }

        // Un carácter ocupa al menos un byte: leer maxBytes caracteres basta para llenar el límite de la respuesta.
        Result<DefinitionDto> read = await schemaReader.GetDefinitionAsync(database, schemaName, objectName, maxBytes, cancellationToken);
        if (read.IsFailure)
        {
            return read.Error;
        }

        return DefinitionTruncator.Fit(read.Value, maxBytes);
    }
}
