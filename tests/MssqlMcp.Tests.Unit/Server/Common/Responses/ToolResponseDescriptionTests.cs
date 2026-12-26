using System.Text.Json;

using ModelContextProtocol.Protocol;

using MssqlMcp.Application.Tables;
using MssqlMcp.Server;
using MssqlMcp.Server.Common;
using MssqlMcp.Server.Common.Responses;

namespace MssqlMcp.Tests.Unit.Server.Common.Responses;

public class ToolResponseDescriptionTests
{
    private static readonly TableDescriptionDto Orders = new TableDescriptionDto(
        "sales",
        "Orders",
        "TABLE",
        [
            new ColumnDto("OrderId", "bigint", false, null, true, null),
            new ColumnDto("Total", "decimal(18,2)", true, "((0))", false, null),
            new ColumnDto("Tax", "decimal(20,3)", true, null, false, "([Total]*[Rate])"),
        ],
        new PrimaryKeyDto("PK_Orders", ["OrderId"]),
        [new ForeignKeyDto("FK_Orders_Customers", ["CustomerId"], "sales", "Customers", ["CustomerId"], "NO_ACTION", "NO_ACTION")],
        [
            new IndexDto("PK_Orders", "CLUSTERED", true, true, ["OrderId"], [], null),
            new IndexDto("IX_Orders_Total", "NONCLUSTERED", false, false, ["Total DESC", "OrderId"], ["Notes", "Code"], "([Total]>(0))"),
        ]);

    [Fact]
    public void Description_FullTable_WritesOneSectionPerTopicInCsv()
    {
        // Act
        CallToolResult response = ToolResponse.Description(Orders);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.Equal(
            "table: sales.Orders\n"
            + "columns:\n"
            + "name,type,nullable,default,identity,computed\r\n"
            + "OrderId,bigint,false,,true,\r\n"
            + "Total,\"decimal(18,2)\",true,((0)),false,\r\n"
            + "Tax,\"decimal(20,3)\",true,,false,([Total]*[Rate])\r\n"
            + "primaryKey: PK_Orders (OrderId)\n"
            + "foreignKeys:\n"
            + "name,columns,references,onDelete,onUpdate\r\n"
            + "FK_Orders_Customers,CustomerId,sales.Customers (CustomerId),NO_ACTION,NO_ACTION\r\n"
            + "indexes:\n"
            + "name,type,unique,primaryKey,columns,included,filter\r\n"
            + "PK_Orders,CLUSTERED,true,true,OrderId,,\r\n"
            + "IX_Orders_Total,NONCLUSTERED,false,false,\"Total DESC, OrderId\",\"Notes, Code\",([Total]>(0))\r\n",
            block.Text);
        Assert.NotEqual(true, response.IsError);
    }

    [Fact]
    public void Description_ViewWithoutKeysOrIndexes_SaysNoneInsteadOfEmptySections()
    {
        // Arrange
        TableDescriptionDto view = new TableDescriptionDto(
            "sales", "vOrderTotals", "VIEW", [new ColumnDto("Total", "int", true, null, false, null)], null, [], []);

        // Act
        CallToolResult response = ToolResponse.Description(view);

        // Assert
        TextContentBlock block = Assert.IsType<TextContentBlock>(Assert.Single(response.Content));
        Assert.StartsWith("view: sales.vOrderTotals\n", block.Text, StringComparison.Ordinal);
        Assert.EndsWith("primaryKey: none\nforeignKeys: none\nindexes: none\n", block.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Description_StructuredContent_IsTheTypedDtoInCamelCase()
    {
        // Act
        CallToolResult response = ToolResponse.Description(Orders);

        // Assert
        JsonElement content = response.StructuredContent!.Value;
        Assert.Equal("Orders", content.GetProperty("name").GetString());
        JsonElement column = content.GetProperty("columns")[0];
        Assert.True(column.GetProperty("identity").GetBoolean());
        Assert.Equal(JsonValueKind.Null, column.GetProperty("default").ValueKind);
        Assert.Equal("PK_Orders", content.GetProperty("primaryKey").GetProperty("name").GetString());
        JsonElement index = content.GetProperty("indexes")[1];
        Assert.Equal("Notes", index.GetProperty("includedColumns")[0].GetString());
        Assert.Equal("([Total]>(0))", index.GetProperty("filter").GetString());
        Assert.Equal("sales", content.GetProperty("foreignKeys")[0].GetProperty("referencedSchema").GetString());
    }

    [Fact]
    public void Description_StructuredContent_DeserializesBackToTheSameDto()
    {
        // Act
        CallToolResult response = ToolResponse.Description(Orders);

        // Assert
        // Si cambia el DTO, el esquema de salida publicado y el JSON real cambian juntos: los dos salen del mismo tipo.
        TableDescriptionDto? roundTrip = response.StructuredContent!.Value.Deserialize(McpJsonContext.Default.TableDescriptionDto);
        Assert.NotNull(roundTrip);
        Assert.Equal(Orders.Columns, roundTrip.Columns);
        Assert.Equal(Orders.PrimaryKey!.Columns, roundTrip.PrimaryKey!.Columns);
        Assert.Equal(Orders.Indexes[1].Columns, roundTrip.Indexes[1].Columns);
    }

    [Fact]
    public void Description_NullDescription_ThrowsArgumentNullException()
    {
        // Act
        Exception? exception = Record.Exception(() => ToolResponse.Description(null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }
}
