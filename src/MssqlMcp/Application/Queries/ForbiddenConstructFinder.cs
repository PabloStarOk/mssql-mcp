using Microsoft.SqlServer.TransactSql.ScriptDom;

using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Queries;

/// <summary>
/// Recorre el árbol de la consulta y se queda con el primer elemento prohibido que encuentra.
/// </summary>
internal sealed class ForbiddenConstructFinder : TSqlFragmentVisitor
{
    private static readonly string[] SystemPrefixes = ["sp_", "xp_"];

    public Error? Found { get; private set; }

    public override void Visit(OpenRowsetTableReference node)
    {
        Report(SqlValidationErrors.ForbiddenFunction("OPENROWSET"));
    }

    public override void Visit(BulkOpenRowset node)
    {
        Report(SqlValidationErrors.ForbiddenFunction("OPENROWSET(BULK)"));
    }

    public override void Visit(InternalOpenRowset node)
    {
        Report(SqlValidationErrors.ForbiddenFunction("OPENROWSET"));
    }

    public override void Visit(OpenQueryTableReference node)
    {
        Report(SqlValidationErrors.ForbiddenFunction("OPENQUERY"));
    }

    public override void Visit(AdHocTableReference node)
    {
        Report(SqlValidationErrors.ForbiddenFunction("OPENDATASOURCE"));
    }

    public override void Visit(OpenXmlTableReference node)
    {
        Report(SqlValidationErrors.ForbiddenFunction("OPENXML"));
    }

    public override void Visit(NextValueForExpression node)
    {
        Report(SqlValidationErrors.NextValueFor);
    }

    public override void Visit(NamedTableReference node)
    {
        CheckObjectName(node.SchemaObject);
    }

    public override void Visit(SchemaObjectFunctionTableReference node)
    {
        CheckObjectName(node.SchemaObject);
    }

    public override void Visit(FunctionCall node)
    {
        if (HasSystemPrefix(node.FunctionName?.Value))
        {
            Report(SqlValidationErrors.SystemProcedure(node.FunctionName!.Value));
        }
    }

    private static bool HasSystemPrefix(string? name)
    {
        return name is not null
            && SystemPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    private void CheckObjectName(SchemaObjectName? name)
    {
        if (name is null)
        {
            return;
        }

        if (name.ServerIdentifier is not null)
        {
            Report(SqlValidationErrors.LinkedServer(name.ServerIdentifier.Value));
        }
        else if (HasSystemPrefix(name.BaseIdentifier?.Value))
        {
            Report(SqlValidationErrors.SystemProcedure(name.BaseIdentifier!.Value));
        }
    }

    /// <summary>
    /// Se conserva el primero: los demás solo repetirían el rechazo.
    /// </summary>
    private void Report(Error error)
    {
        Found ??= error;
    }
}
