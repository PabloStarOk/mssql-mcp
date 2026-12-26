using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using MssqlMcp.Application.Common.Options;
using MssqlMcp.Application.Common.Output;
using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Queries;
using MssqlMcp.Infrastructure.SqlServer;

namespace MssqlMcp.Infrastructure.Queries;

/// <summary>
/// Ejecuta la consulta ya validada dentro de una transacción que siempre se revierte (defensa en profundidad: el login
/// de solo lectura es la garantía real). Lee en flujo y se detiene en cuanto la siguiente fila superaría el límite de bytes.
/// </summary>
internal sealed class QueryExecutor(ISqlConnectionFactory connectionFactory, IOptions<McpConfiguration> options) : IQueryExecutor
{
    public async Task<Result<ResultSet>> ExecuteAsync(string? database, string sql, CancellationToken cancellationToken = default)
    {
        Result<SqlConnection> opened = await connectionFactory.OpenAsync(database, cancellationToken);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        McpConfiguration configuration = options.Value;

        await using SqlConnection connection = opened.Value;

        // Al salir sin Commit (por éxito, error o cancelación) la transacción se revierte; el grupo de conexiones
        // también la deshace al reutilizar la conexión.
        await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection, transaction) { CommandTimeout = configuration.TimeoutSeconds };
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<ColumnInfo> columns = [];
        List<Func<SqlDataReader, int, object?>> readers = [];
        for (int ordinal = 0; ordinal < reader.FieldCount; ordinal++)
        {
            string typeName = SqlValueReaders.SimplifyTypeName(reader.GetDataTypeName(ordinal));
            columns.Add(new ColumnInfo(reader.GetName(ordinal), typeName));
            readers.Add(SqlValueReaders.For(typeName));
        }

        ResultSetBuilder builder = new ResultSetBuilder(columns, configuration.MaxResponseBytes, configuration.MaxCellChars);
        SqlDataReaderRow row = new SqlDataReaderRow(reader, readers);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!builder.TryAddRow(row))
            {
                // Quedan filas sin leer: se cancela el comando para que cerrar el lector no las descargue todas.
                command.Cancel();
                break;
            }
        }

        return builder.Build();
    }
}
