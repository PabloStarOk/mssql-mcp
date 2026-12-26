using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Queries;

namespace MssqlMcp.Tests.Unit.Application.Queries;

public class SqlValidatorTests
{
    private readonly SqlValidator _validator = new SqlValidator();

    [Theory]
    [InlineData("SELECT 1")]
    [InlineData("select 1")]
    [InlineData("SELECT 1;")]
    [InlineData("SELECT TOP 10 * FROM sales.Orders")]
    [InlineData("SELECT * FROM sales.Orders ORDER BY OrderId OFFSET 10 ROWS FETCH NEXT 5 ROWS ONLY")]
    [InlineData("SELECT c.Name, COUNT(*) FROM sales.Customers c JOIN sales.Orders o ON o.CustomerId = c.CustomerId GROUP BY c.Name HAVING COUNT(*) > 1")]
    [InlineData("SELECT * FROM [sales].[Orders]")]
    [InlineData("SELECT * FROM \"sales\".\"Orders\"")]
    [InlineData("SELECT * FROM SpikeDb.sales.Orders")] // tres partes (otra base de datos)
    [InlineData("WITH t AS (SELECT 1 AS a) SELECT a FROM t")]
    [InlineData("WITH a AS (SELECT 1 AS x), b AS (SELECT x FROM a) SELECT * FROM b")]
    [InlineData("SELECT 1 UNION ALL SELECT 2")]
    [InlineData("SELECT 1 EXCEPT SELECT 2")]
    [InlineData("SELECT * FROM sales.Orders WHERE OrderId IN (SELECT OrderId FROM sales.Orders)")]
    [InlineData("SELECT (SELECT MAX(OrderId) FROM sales.Orders)")]
    [InlineData("SELECT * FROM sales.Customers FOR XML PATH")]
    [InlineData("SELECT * FROM sales.Orders OPTION (MAXDOP 1)")]
    [InlineData("SELECT * FROM sales.Orders WITH (NOLOCK)")]
    [InlineData("SELECT * FROM OPENJSON('[1,2]')")]
    [InlineData("SELECT * FROM sys.dm_exec_sessions")]
    [InlineData("SELECT * FROM sys.fn_my_permissions(NULL, 'DATABASE')")]
    [InlineData("SELECT dbo.fn_Double(2)")]
    [InlineData("SELECT * FROM vOrderTotals")]
    [InlineData("SELECT 'DROP TABLE a' AS text")] // la palabra clave está en un literal
    [InlineData("SELECT 1 -- ; DROP TABLE a")] // y aquí en un comentario
    [InlineData("SELECT 1 /* ; DELETE FROM a */")]
    [InlineData("SELECT /* INTO x */ 1")]
    [InlineData("SELECT [DROP] FROM [DELETE]")] // nombres entre corchetes
    [InlineData("SELECT 'Ana''s' + N'ñ'")]
    [InlineData("SELECT sp.name FROM sys.objects sp")] // alias que empieza por sp, no por sp_
    [InlineData("SELECT * FROM sales.Specs")] // "Sp" sin guion bajo
    [InlineData("SELECT *\nFROM sales.Orders\r\nWHERE 1 = 1")]
    public void Validate_ReadOnlySelect_Succeeds(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.True(result.IsSuccess, result.Error?.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void Validate_EmptyText_FailsWithEmptyQuery(string? sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(SqlValidationErrors.EmptyQuery, result.Error);
    }

    [Theory]
    [InlineData("INSERT INTO sales.Orders (CustomerId) VALUES (1)")]
    [InlineData("UPDATE sales.Orders SET Total = 0")]
    [InlineData("DELETE FROM sales.Orders")]
    [InlineData("MERGE sales.Orders AS t USING (SELECT 1 AS a) AS s ON 1 = 0 WHEN NOT MATCHED THEN INSERT (CustomerId) VALUES (1);")]
    [InlineData("TRUNCATE TABLE sales.Orders")]
    [InlineData("DROP TABLE sales.Orders")]
    [InlineData("CREATE TABLE t (a int)")]
    [InlineData("ALTER TABLE sales.Orders ADD x int")]
    [InlineData("GRANT SELECT ON sales.Orders TO public")]
    [InlineData("EXEC dbo.usp_Hello")]
    [InlineData("EXECUTE ('SELECT 1')")]
    [InlineData("SELEC oops")] // ScriptDom lo interpreta como EXEC
    [InlineData("DECLARE @a int = 1")]
    [InlineData("SET NOCOUNT ON")]
    [InlineData("USE master")]
    [InlineData("WAITFOR DELAY '00:00:10'")]
    [InlineData("BEGIN TRANSACTION")]
    [InlineData("SHUTDOWN")]
    [InlineData("BACKUP DATABASE SpikeDb TO DISK = 'x'")]
    [InlineData("WITH t AS (SELECT 1 AS a) DELETE FROM t")] // un CTE no convierte la sentencia en SELECT
    [InlineData("WITH t AS (SELECT 1 AS a) UPDATE t SET a = 2")]
    [InlineData("/* SELECT 1 */ DELETE FROM sales.Orders")] // el comentario no cuenta
    public void Validate_NotASelectStatement_FailsWithNotASelect(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(SqlValidationErrors.NotASelect, result.Error);
    }

    [Theory]
    [InlineData("SELECT 1; DROP TABLE a")]
    [InlineData("SELECT 1; SELECT 2")]
    [InlineData("SELECT 1;\nDELETE FROM sales.Orders;")]
    [InlineData("SELECT 1 SELECT 2")]
    [InlineData("SELECT 1; EXEC xp_cmdshell 'dir'")]
    [InlineData("DELETE FROM sales.Orders; SELECT 1")]
    [InlineData("SELECT 1\nGO\nSELECT 2")] // GO es un separador de lotes para ScriptDom, no un error de sintaxis
    [InlineData("GO")]
    public void Validate_MoreThanOneStatement_FailsWithMultipleStatements(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(SqlValidationErrors.MultipleStatements, result.Error);
    }

    [Theory]
    [InlineData("SELECT * INTO #t FROM sales.Orders")]
    [InlineData("SELECT * INTO sales.Copy FROM sales.Orders")]
    [InlineData("SELECT 1 AS a INTO dbo.NewTable")]
    [InlineData("WITH t AS (SELECT 1 AS a) SELECT a INTO #x FROM t")]
    public void Validate_SelectInto_FailsWithSelectInto(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(SqlValidationErrors.SelectInto, result.Error);
    }

    [Theory]
    [InlineData("SELECT * FROM OPENROWSET('SQLNCLI', 'Server=x;', 'SELECT 1')", "OPENROWSET")]
    [InlineData("SELECT * FROM OPENROWSET(BULK 'C:\\a.csv', SINGLE_CLOB) AS t", "OPENROWSET")]
    [InlineData("SELECT * FROM OPENQUERY(Linked, 'SELECT 1')", "OPENQUERY")]
    [InlineData("SELECT * FROM OPENDATASOURCE('SQLNCLI', 'Data Source=x').db.dbo.t", "OPENDATASOURCE")]
    [InlineData("SELECT * FROM OPENXML(@handle, '/a') WITH (x int)", "OPENXML")]
    [InlineData("select * from openrowset('SQLNCLI', 'Server=x;', 'SELECT 1')", "OPENROWSET")] // minúsculas
    [InlineData("SELECT 1 WHERE EXISTS (SELECT * FROM OPENQUERY(L, 'SELECT 1'))", "OPENQUERY")] // en una subconsulta
    [InlineData("WITH t AS (SELECT * FROM OPENQUERY(L, 'SELECT 1')) SELECT * FROM t", "OPENQUERY")] // en un CTE
    public void Validate_ExternalDataFunctions_FailWithTheFunctionName(string sql, string name)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains(name, result.Error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SELECT * FROM master.dbo.sp_who")]
    [InlineData("SELECT * FROM sp_helpdb")]
    [InlineData("SELECT * FROM SP_Who")] // mayúsculas
    [InlineData("SELECT * FROM xp_dirtree('c:\\', 1, 1)")]
    [InlineData("SELECT * FROM master.dbo.xp_dirtree('c:\\', 1, 1)")]
    [InlineData("SELECT dbo.sp_something(1)")]
    [InlineData("SELECT master.dbo.xp_fileexist('x')")]
    [InlineData("SELECT * FROM sales.Orders WHERE OrderId IN (SELECT id FROM dbo.sp_x)")]
    public void Validate_SystemProcedureNames_FailWithSystemProcedure(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(nameof(SqlValidator) + "." + nameof(SqlValidationErrors.SystemProcedure), result.Error?.Code);
    }

    [Theory]
    [InlineData("SELECT * FROM LinkedServer.SpikeDb.sales.Orders")]
    [InlineData("SELECT * FROM [srv].[db].[dbo].[t]")]
    public void Validate_FourPartName_FailsWithLinkedServer(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(nameof(SqlValidator) + "." + nameof(SqlValidationErrors.LinkedServer), result.Error?.Code);
    }

    [Theory]
    [InlineData("SELECT NEXT VALUE FOR dbo.Seq")]
    [InlineData("SELECT NEXT VALUE FOR dbo.Seq OVER (ORDER BY OrderId) FROM sales.Orders")]
    public void Validate_NextValueFor_FailsWithNextValueFor(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(SqlValidationErrors.NextValueFor, result.Error);
    }

    [Theory]
    [InlineData("SELECT FROM")]
    [InlineData("SELECT * FROM")]
    [InlineData("SELECT (1")]
    [InlineData("SELECT 'sin cerrar")]
    [InlineData("SELECT 1 /* sin cerrar")]
    [InlineData("SELECT * FROM sales.Orders WHERE")]
    public void Validate_SyntaxError_FailsWithSyntaxAndPositionInSpanish(string sql)
    {
        // Act
        Result result = _validator.Validate(sql);

        // Assert
        Assert.Equal(nameof(SqlValidator) + "." + nameof(SqlValidationErrors.Syntax), result.Error?.Code);
        Assert.StartsWith("Error de sintaxis en la línea ", result.Error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_SyntaxErrorOnSecondLine_ReportsLineAndColumn()
    {
        // Act
        Result result = _validator.Validate("SELECT 1\nFROM FROM");

        // Assert
        Assert.Equal(nameof(SqlValidator) + "." + nameof(SqlValidationErrors.Syntax), result.Error?.Code);
        Assert.Contains("línea 2", result.Error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RejectedQuery_DoesNotRepeatTheLiteralsInTheMessage()
    {
        // Act
        Result result = _validator.Validate("DELETE FROM hr.Salaries WHERE Name = 'Ana-secreta'");

        // Assert
        Assert.True(result.IsFailure);
        Assert.DoesNotContain("Ana-secreta", result.Error.Message);
        Assert.DoesNotContain("Salaries", result.Error.Message);
    }

    [Fact]
    public void Validate_CalledTwiceWithTheSameValidator_GivesTheSameAnswer()
    {
        // Act
        Result first = _validator.Validate("SELECT 1");
        Result rejected = _validator.Validate("DELETE FROM a");
        Result second = _validator.Validate("SELECT 1");

        // Assert
        Assert.True(first.IsSuccess);
        Assert.True(rejected.IsFailure);
        Assert.True(second.IsSuccess);
    }

    [Fact]
    public async Task Validate_CalledFromManyThreads_GivesCorrectAnswers()
    {
        // Arrange
        // El validador se comparte entre peticiones: no debe haber estado compartido entre hilos.
        Task<bool>[] tasks = Enumerable.Range(0, 64)
            .Select(i => Task.Run(() =>
            {
                bool allowed = _validator.Validate("SELECT " + i).IsSuccess;
                bool rejected = _validator.Validate("DELETE FROM t WHERE a = " + i).IsFailure;
                return allowed && rejected;
            }))
            .ToArray();

        // Act
        bool[] results = await Task.WhenAll(tasks);

        // Assert
        Assert.All(results, Assert.True);
    }
}
