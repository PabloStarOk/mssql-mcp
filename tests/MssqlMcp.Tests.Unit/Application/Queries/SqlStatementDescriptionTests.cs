using MssqlMcp.Application.Queries;

namespace MssqlMcp.Tests.Unit.Application.Queries;

public class SqlStatementDescriptionTests
{
    [Fact]
    public void Describe_KnownStatement_ReturnsLengthAndSha256Prefix()
    {
        // Act
        SqlStatementDescription description = SqlStatementDescription.Describe("SELECT 1");

        // Assert
        Assert.Equal(8, description.Length);
        Assert.Equal("e004ebd5", description.Sha256Prefix); // SHA-256("SELECT 1") empieza por e004ebd5
    }

    [Fact]
    public void Describe_SameStatementTwice_ReturnsSameDescription()
    {
        // Act
        SqlStatementDescription first = SqlStatementDescription.Describe("SELECT name FROM sales.Customers");
        SqlStatementDescription second = SqlStatementDescription.Describe("SELECT name FROM sales.Customers");

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Describe_DifferentStatements_ReturnDifferentPrefixes()
    {
        // Act
        SqlStatementDescription first = SqlStatementDescription.Describe("SELECT 1");
        SqlStatementDescription second = SqlStatementDescription.Describe("SELECT 2");

        // Assert
        Assert.NotEqual(first.Sha256Prefix, second.Sha256Prefix);
    }

    [Fact]
    public void Describe_StatementWithLiteral_DoesNotContainTheText()
    {
        // Act
        SqlStatementDescription description = SqlStatementDescription.Describe("SELECT * FROM hr.Salaries WHERE Name = 'Ana'");

        // Assert
        Assert.DoesNotContain("Ana", description.ToString());
        Assert.DoesNotContain("Salaries", description.ToString());
    }

    [Fact]
    public void Describe_NullStatement_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => SqlStatementDescription.Describe(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }
}
