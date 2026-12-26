using Microsoft.Extensions.DependencyInjection;

using MssqlMcp.Application;
using MssqlMcp.Application.Validation;

namespace MssqlMcp.Tests.Unit.Application;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_Always_RegistersTheSqlValidatorAsASingleton()
    {
        // Arrange
        ServiceCollection services = new ServiceCollection();
        services.AddApplication();
        using ServiceProvider provider = services.BuildServiceProvider();

        // Act
        ISqlValidator first = provider.GetRequiredService<ISqlValidator>();
        ISqlValidator second = provider.GetRequiredService<ISqlValidator>();

        // Assert
        Assert.IsType<SqlValidator>(first);
        Assert.Same(first, second);
    }
}
