using System.Data.SqlTypes;
using System.Globalization;

using MssqlMcp.Application.Common.Output;

namespace MssqlMcp.Tests.Unit.Application.Common.Output;

public class CellFormatterTests
{
    private const int MaxChars = 4000;

    public static TheoryData<object?, string, string?> TypeMapping => new TheoryData<object?, string, string?>
    {
        // NULL
        { null, "Null", null },
        { DBNull.Value, "Null", null },

        // bit y enteros pequeños: número o booleano JSON
        { true, "Boolean", "true" },
        { false, "Boolean", "false" },
        { (byte)255, "Number", "255" },
        { (short)-32768, "Number", "-32768" },
        { 42, "Number", "42" },
        { int.MinValue, "Number", "-2147483648" },

        // float y real
        { 1.5d, "Number", "1.5" },
        { -0.25d, "Number", "-0.25" },
        { 1e20d, "Number", "1E+20" },
        { 0.1f, "Number", "0.1" },
        { 3.4028235E+38f, "Number", "3.4028235E+38" },

        // bigint y decimal: texto, no número
        { long.MaxValue, "String", "9223372036854775807" },
        { long.MinValue, "String", "-9223372036854775808" },
        { 1.5m, "String", "1.5" },
        { 12.3400m, "String", "12.3400" },
        { -0.05m, "String", "-0.05" },
        { decimal.MaxValue, "String", "79228162514264337593543950335" },
        { SqlDecimal.Parse("12345678901234567890123456.1234567890"), "String", "12345678901234567890123456.1234567890" },

        // fechas y horas
        { new DateOnly(2026, 12, 25), "String", "2026-12-25" },
        { new DateOnly(1, 1, 1), "String", "0001-01-01" },
        { new TimeOnly(20, 10, 5, 123), "String", "20:10:05.1230000" },
        { new TimeOnly(0, 0, 0), "String", "00:00:00.0000000" },
        { new DateTime(2026, 12, 25, 20, 10, 0, DateTimeKind.Unspecified), "String", "2026-12-25T20:10:00.0000000" },
        { new DateTime(2026, 12, 25, 20, 10, 0, 123, DateTimeKind.Unspecified).AddTicks(4567), "String", "2026-12-25T20:10:00.1234567" },
        { new DateTimeOffset(2026, 12, 25, 20, 10, 0, TimeSpan.FromHours(-5)), "String", "2026-12-25T20:10:00.0000000-05:00" },
        { new DateTimeOffset(2026, 12, 25, 20, 10, 0, TimeSpan.Zero), "String", "2026-12-25T20:10:00.0000000+00:00" },

        // uniqueidentifier
        { Guid.Parse("A0EEBC99-9C0B-4EF8-BB6D-6BB9BD380A11"), "String", "a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11" },

        // texto
        { "hola", "String", "hola" },
        { string.Empty, "String", string.Empty },
        { "Ñandú, café ☕", "String", "Ñandú, café ☕" },

        // binary, varbinary, timestamp
        { new byte[] { 0x01, 0xAB, 0xFF }, "String", "0x01ABFF" },
        { Array.Empty<byte>(), "String", "0x" },

        // tipos ilegibles
        { new UnsupportedValue("geography"), "String", "<tipo no soportado: geography>" },
        { new UnsupportedValue("hierarchyid"), "String", "<tipo no soportado: hierarchyid>" },
    };

    [Theory]
    [MemberData(nameof(TypeMapping))]
    public void Format_EachMappedType_ProducesTheExpectedKindAndText(object? value, string kind, string? text)
    {
        // Act
        FormattedCell cell = CellFormatter.Format(value, MaxChars);

        // Assert
        Assert.Equal(kind, cell.Kind.ToString());
        Assert.Equal(text, cell.Text);
    }

    [Theory]
    [InlineData("es-CO")] // coma decimal
    [InlineData("ar-SA")] // calendario Hijri y dígitos distintos
    [InlineData("de-DE")]
    public void Format_UnderAnyCulture_StillUsesInvariantFormats(string cultureName)
    {
        // Arrange
        CultureInfo original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(cultureName);

        try
        {
            // Act
            string?[] texts =
            [
                CellFormatter.Format(1.5m, MaxChars).Text,
                CellFormatter.Format(1.5d, MaxChars).Text,
                CellFormatter.Format(0.1f, MaxChars).Text,
                CellFormatter.Format(1234567, MaxChars).Text,
                CellFormatter.Format(new DateOnly(2026, 12, 25), MaxChars).Text,
                CellFormatter.Format(new TimeOnly(20, 10, 5), MaxChars).Text,
                CellFormatter.Format(new DateTime(2026, 12, 25, 20, 10, 0, DateTimeKind.Unspecified), MaxChars).Text,
                CellFormatter.Format(SqlDecimal.Parse("-0.0500"), MaxChars).Text,
                CellFormatter.Format(TimeSpan.FromSeconds(3723), MaxChars).Text,
            ];

            // Assert
            Assert.Equal(
                ["1.5", "1.5", "0.1", "1234567", "2026-12-25", "20:10:05.0000000", "2026-12-25T20:10:00.0000000", "-0.0500", "01:02:03"],
                texts);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Format_NonFiniteDouble_IsATextNotAJsonNumber(double value)
    {
        // Act
        FormattedCell cell = CellFormatter.Format(value, MaxChars);

        // Assert
        Assert.Equal(CellKind.String, cell.Kind);
    }

    [Fact]
    public void Format_NonFiniteFloat_IsATextNotAJsonNumber()
    {
        // Act
        FormattedCell cell = CellFormatter.Format(float.NaN, MaxChars);

        // Assert
        Assert.Equal(CellKind.String, cell.Kind);
    }

    [Fact]
    public void Format_TextLongerThanTheLimit_IsCutWithAMarker()
    {
        // Act
        FormattedCell cell = CellFormatter.Format(new string('a', 20), 16);

        // Assert
        Assert.Equal(CellKind.String, cell.Kind);
        Assert.Equal(new string('a', 16) + "…[truncado: 20 caracteres en total]", cell.Text);
    }

    [Theory]
    [InlineData(16)] // exactamente el límite
    [InlineData(17)]
    public void Format_TextWithinTheLimit_IsNotTouched(int length)
    {
        // Arrange
        string text = new string('b', length);

        // Act
        FormattedCell cell = CellFormatter.Format(text, 16);

        // Assert
        Assert.Equal(length <= 16 ? text : new string('b', 16) + $"…[truncado: {length} caracteres en total]", cell.Text);
    }

    [Fact]
    public void Format_CutWouldSplitASurrogatePair_KeepsThePairOutRatherThanBreakingIt()
    {
        // Arrange
        // "ab" + 😀 (dos unidades UTF-16) + "cd": cortar en 3 dejaría la mitad del emoji.
        string text = "ab😀cd";

        // Act
        FormattedCell cell = CellFormatter.Format(text, 3);

        // Assert
        Assert.Equal("ab…[truncado: 6 caracteres en total]", cell.Text);
    }

    [Fact]
    public void Format_CutLandsExactlyAfterASurrogatePair_KeepsThePair()
    {
        // Act
        FormattedCell cell = CellFormatter.Format("ab😀cd", 4);

        // Assert
        Assert.Equal("ab😀…[truncado: 6 caracteres en total]", cell.Text);
    }

    [Fact]
    public void Format_BinaryLongerThanTheLimit_IsCutWithAMarkerInBytes()
    {
        // Arrange
        byte[] bytes = Enumerable.Range(1, 10).Select(static i => (byte)i).ToArray();

        // Act
        FormattedCell cell = CellFormatter.Format(bytes, 16); // 16 caracteres hexadecimales = 8 bytes

        // Assert
        Assert.Equal("0x0102030405060708…[truncado: 10 bytes en total]", cell.Text);
    }

    [Fact]
    public void Format_BinaryExactlyAtTheLimit_IsNotTouched()
    {
        // Act
        FormattedCell cell = CellFormatter.Format(new byte[8], 16);

        // Assert
        Assert.Equal("0x0000000000000000", cell.Text);
    }

    [Fact]
    public void Format_FormattableTypeWithoutASpecificRule_UsesItsInvariantText()
    {
        // Act
        FormattedCell cell = CellFormatter.Format(TimeSpan.FromSeconds(3723), MaxChars);

        // Assert
        Assert.Equal(CellKind.String, cell.Kind);
        Assert.Equal("01:02:03", cell.Text);
    }

    [Fact]
    public void Format_UnknownObject_UsesToString()
    {
        // Act
        FormattedCell cell = CellFormatter.Format(new Uri("http://example.test/a"), MaxChars);

        // Assert
        Assert.Equal("http://example.test/a", cell.Text);
    }
}
