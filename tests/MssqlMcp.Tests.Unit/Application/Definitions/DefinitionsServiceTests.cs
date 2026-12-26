using Moq;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Definitions;

namespace MssqlMcp.Tests.Unit.Application.Definitions;

public class DefinitionsServiceTests
{
    private readonly Mock<ISchemaReader> _reader = new Mock<ISchemaReader>();

    [Fact]
    public async Task GetAsync_ValidNames_AreTrimmedAndPassedWithTheCharacterLimit()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "usp_Hello", "PROCEDURE", "SELECT 1", false, 8);
        _reader.Setup(r => r.GetDefinitionAsync("SpikeDb", "dbo", "usp_Hello", 1024, It.IsAny<CancellationToken>())).ReturnsAsync(definition);
        DefinitionsService service = new DefinitionsService(_reader.Object);

        // Act
        Result<DefinitionDto> result = await service.GetAsync("SpikeDb", " dbo ", " usp_Hello ", 1024, CancellationToken.None);

        // Assert
        Assert.Same(definition, result.Value);
    }

    [Fact]
    public async Task GetAsync_TextOverTheByteLimit_IsCutAndMarkedAsTruncated()
    {
        // Arrange
        DefinitionDto definition = new DefinitionDto("dbo", "p", "PROCEDURE", "0123456789", false, 10);
        _reader.Setup(r => r.GetDefinitionAsync(null, "dbo", "p", 4, It.IsAny<CancellationToken>())).ReturnsAsync(definition);
        DefinitionsService service = new DefinitionsService(_reader.Object);

        // Act
        Result<DefinitionDto> result = await service.GetAsync(null, "dbo", "p", 4, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("0123", result.Value.Definition);
        Assert.True(result.Value.Truncated);
        Assert.Equal(10, result.Value.TotalChars);
    }

    [Theory]
    [InlineData(null, "n", "schema")]
    [InlineData(" ", "n", "schema")]
    [InlineData("s", null, "name")]
    [InlineData("s", "", "name")]
    public async Task GetAsync_MissingName_ReturnsARequiredError(string? schema, string? name, string parameter)
    {
        // Arrange
        DefinitionsService service = new DefinitionsService(_reader.Object);

        // Act
        Result<DefinitionDto> result = await service.GetAsync(null, schema, name, 100, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(DefinitionErrors.Required(parameter), result.Error);
        _reader.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, "schema")]
    [InlineData(true, "name")]
    public async Task GetAsync_NameTooLong_ReturnsAValidationError(bool forName, string parameter)
    {
        // Arrange
        string tooLong = new string('x', 129);
        DefinitionsService service = new DefinitionsService(_reader.Object);

        // Act
        Result<DefinitionDto> result = await service.GetAsync(null, forName ? "s" : tooLong, forName ? tooLong : "n", 100, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(DefinitionErrors.InvalidName(parameter, 128), result.Error);
        _reader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAsync_ReaderFails_ReturnsTheSameError()
    {
        // Arrange
        Error error = DefinitionErrors.NotReadable("dbo", "p");
        _reader.Setup(r => r.GetDefinitionAsync(null, "dbo", "p", 100, It.IsAny<CancellationToken>())).ReturnsAsync(error);
        DefinitionsService service = new DefinitionsService(_reader.Object);

        // Act
        Result<DefinitionDto> result = await service.GetAsync(null, "dbo", "p", 100, CancellationToken.None);

        // Assert
        Assert.Equal(error, result.Error);
    }
}
