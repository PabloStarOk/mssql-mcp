using MssqlMcp.Application.Common.Options;

namespace MssqlMcp.Tests.Unit.Application.Common.Options;

public class McpConfigurationTests
{
    [Fact]
    public void ToString_Always_DoesNotExposeTheConnectionString()
    {
        // Arrange
        const string password = "s3cret-password";
        McpConfiguration configuration = new McpConfiguration
        {
            ConnectionString = $"Server=localhost;User Id=reader;Password={password}",
            LogLevel = "Warning",
        };

        // Act
        string text = configuration.ToString();

        // Assert
        Assert.DoesNotContain(password, text);
        Assert.DoesNotContain("Server=localhost", text);
        Assert.Contains("Warning", text);
        Assert.Contains("RequireReadOnlyLogin = True", text);
        Assert.Contains("VerifyConnectionOnStartup = True", text);
    }
}
