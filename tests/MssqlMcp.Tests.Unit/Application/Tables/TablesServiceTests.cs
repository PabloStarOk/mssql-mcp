using Moq;

using MssqlMcp.Application.Common.Results;
using MssqlMcp.Application.Common.Schema;
using MssqlMcp.Application.Tables;

namespace MssqlMcp.Tests.Unit.Application.Tables;

public class TablesServiceTests
{
    private readonly Mock<ISchemaReader> _reader = new Mock<ISchemaReader>();

    [Fact]
    public async Task GetAllAsync_ValidFilters_PassesThemToTheReaderAndReturnsItsTables()
    {
        // Arrange
        IReadOnlyList<TableDto> tables = [new TableDto("sales", "Orders", "TABLE", 42)];
        SetupReader(Result<IReadOnlyList<TableDto>>.Success(tables));
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<IReadOnlyList<TableDto>> result = await service.GetAllAsync("SpikeDb", "sales", true, "Ord%", CancellationToken.None);

        // Assert
        Assert.Same(tables, result.Value);
        _reader.Verify(r => r.GetTablesAsync("SpikeDb", "sales", true, "Ord%", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetAllAsync_BlankFilters_AreTreatedAsNoFilter(string? blank)
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesService service = new TablesService(_reader.Object);

        // Act
        await service.GetAllAsync(null, blank, false, blank, CancellationToken.None);

        // Assert
        _reader.Verify(r => r.GetTablesAsync(null, null, false, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_FiltersWithSurroundingSpaces_AreTrimmed()
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesService service = new TablesService(_reader.Object);

        // Act
        await service.GetAllAsync(null, " sales ", false, " Ord% ", CancellationToken.None);

        // Assert
        _reader.Verify(r => r.GetTablesAsync(null, "sales", false, "Ord%", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_FiltersAtTheMaximumLength_AreAccepted()
    {
        // Arrange
        SetupReader(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<IReadOnlyList<TableDto>> result = await service.GetAllAsync(
            null, new string('s', TablesService.MaxSchemaLength), false, new string('n', TablesService.MaxNameLikeLength), CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(TablesService.MaxSchemaLength + 1, false, "schema")]
    [InlineData(TablesService.MaxNameLikeLength + 1, true, "nameLike")]
    public async Task GetAllAsync_FilterTooLong_ReturnsAValidationErrorNamingTheParameter(int length, bool forNameLike, string parameter)
    {
        // Arrange
        string tooLong = new string('x', length);
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<IReadOnlyList<TableDto>> result = await service.GetAllAsync(
            null, forNameLike ? null : tooLong, false, forNameLike ? tooLong : null, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains($"'{parameter}'", result.Error.Message, StringComparison.Ordinal);
        _reader.Verify(
            r => r.GetTablesAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("sa\0les", null)]
    [InlineData(null, "Ord\0%")]
    public async Task GetAllAsync_FilterWithANullCharacter_ReturnsAValidationError(string? schema, string? nameLike)
    {
        // Arrange
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<IReadOnlyList<TableDto>> result = await service.GetAllAsync(null, schema, false, nameLike, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TableErrors.InvalidFilter("x", 1).Code, result.Error.Code);
    }

    [Fact]
    public async Task GetAllAsync_ReaderFails_ReturnsTheSameError()
    {
        // Arrange
        Error error = new Error(ErrorType.NotFound, "X.NotFound", "no existe");
        SetupReader(Result<IReadOnlyList<TableDto>>.Failure(error));
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<IReadOnlyList<TableDto>> result = await service.GetAllAsync("nope", null, false, null, CancellationToken.None);

        // Assert
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task GetAllAsync_Always_PassesTheCancellationTokenToTheReader()
    {
        // Arrange
        using CancellationTokenSource source = new CancellationTokenSource();
        _reader.Setup(r => r.GetTablesAsync(null, null, false, null, source.Token)).ReturnsAsync(Result<IReadOnlyList<TableDto>>.Success([]));
        TablesService service = new TablesService(_reader.Object);

        // Act
        await service.GetAllAsync(null, null, false, null, source.Token);

        // Assert
        _reader.Verify(r => r.GetTablesAsync(null, null, false, null, source.Token), Times.Once);
    }

    [Fact]
    public async Task DescribeAsync_ValidNames_AreTrimmedAndPassedToTheReader()
    {
        // Arrange
        TableDescriptionDto description = new TableDescriptionDto("sales", "Orders", "TABLE", [], null, [], []);
        _reader.Setup(r => r.GetTableAsync("SpikeDb", "sales", "Orders", It.IsAny<CancellationToken>())).ReturnsAsync(description);
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<TableDescriptionDto> result = await service.DescribeAsync("SpikeDb", " sales ", " Orders ", CancellationToken.None);

        // Assert
        Assert.Same(description, result.Value);
    }

    [Theory]
    [InlineData(null, "t", "schema")]
    [InlineData("  ", "t", "schema")]
    [InlineData("s", null, "table")]
    [InlineData("s", "", "table")]
    public async Task DescribeAsync_MissingName_ReturnsARequiredError(string? schema, string? table, string parameter)
    {
        // Arrange
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<TableDescriptionDto> result = await service.DescribeAsync(null, schema, table, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TableErrors.Required(parameter), result.Error);
        _reader.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(129, false, "schema")]
    [InlineData(129, true, "table")]
    public async Task DescribeAsync_NameTooLong_ReturnsAValidationError(int length, bool forTable, string parameter)
    {
        // Arrange
        string tooLong = new string('x', length);
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<TableDescriptionDto> result = await service.DescribeAsync(null, forTable ? "s" : tooLong, forTable ? tooLong : "t", CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TableErrors.InvalidFilter(parameter, TablesService.MaxSchemaLength), result.Error);
        _reader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DescribeAsync_NameWithANullCharacter_ReturnsAValidationError()
    {
        // Arrange
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<TableDescriptionDto> result = await service.DescribeAsync(null, "s", "t\0x", CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task DescribeAsync_ReaderFails_ReturnsTheSameError()
    {
        // Arrange
        Error error = TableErrors.NotFound("s", "t");
        _reader.Setup(r => r.GetTableAsync(null, "s", "t", It.IsAny<CancellationToken>())).ReturnsAsync(error);
        TablesService service = new TablesService(_reader.Object);

        // Act
        Result<TableDescriptionDto> result = await service.DescribeAsync(null, "s", "t", CancellationToken.None);

        // Assert
        Assert.Equal(error, result.Error);
    }

    private void SetupReader(Result<IReadOnlyList<TableDto>> result)
    {
        _reader
            .Setup(r => r.GetTablesAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }
}
