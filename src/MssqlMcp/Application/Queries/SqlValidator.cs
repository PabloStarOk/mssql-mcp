using Microsoft.SqlServer.TransactSql.ScriptDom;

using MssqlMcp.Application.Common.Results;

namespace MssqlMcp.Application.Queries;

internal sealed class SqlValidator : ISqlValidator
{
    public Result Validate(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return SqlValidationErrors.EmptyQuery;
        }

        // El analizador no es seguro entre hilos: uno por llamada (es barato de crear).
        TSql160Parser parser = new TSql160Parser(initialQuotedIdentifiers: true);
        TSqlFragment fragment;
        IList<ParseError> parseErrors;
        using (StringReader reader = new StringReader(sql))
        {
            fragment = parser.Parse(reader, out parseErrors);
        }

        if (parseErrors.Count > 0)
        {
            ParseError first = parseErrors[0];
            return SqlValidationErrors.Syntax(first.Line, first.Column, first.Message);
        }

        if (fragment is not TSqlScript script || script.Batches.Count != 1 || script.Batches[0].Statements.Count != 1)
        {
            return SqlValidationErrors.MultipleStatements;
        }

        if (script.Batches[0].Statements[0] is not SelectStatement select)
        {
            return SqlValidationErrors.NotASelect;
        }

        if (select.Into is not null)
        {
            return SqlValidationErrors.SelectInto;
        }

        ForbiddenConstructFinder finder = new ForbiddenConstructFinder();
        select.Accept(finder);

        return finder.Found is null ? Result.Success : finder.Found;
    }
}
