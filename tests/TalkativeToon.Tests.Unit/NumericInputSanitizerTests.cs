using FluentAssertions;
using TalkativeToon.Core.Validation;

namespace TalkativeToon.Tests.Unit;

public sealed class NumericInputSanitizerTests
{
    [Theory]
    [InlineData("abc", true, true, "")]
    [InlineData("NaN", true, true, "")]
    [InlineData("Infinity", true, true, "")]
    [InlineData("abc12.34xyz", true, true, "12.34")]
    [InlineData("0,05", false, true, "0.05")]
    [InlineData("-12,5", true, true, "-12.5")]
    [InlineData("-0.5", false, true, "0.5")]
    [InlineData("--5.2.9", true, true, "-5.29")]
    [InlineData("5-3", true, true, "53")]
    [InlineData("12.5", false, false, "125")]
    [InlineData("$45px", false, false, "45")]
    [InlineData("", true, true, "")]
    [InlineData(null, true, true, "")]
    public void SanitizeText_ShouldStripLettersAndInvalidCharacters(
        string? raw, bool allowNegative, bool allowDecimal, string expected)
    {
        NumericInputSanitizer.SanitizeText(raw, allowNegative, allowDecimal).Should().Be(expected);
    }

    [Theory]
    [InlineData("0.05", 0.01, 20.0, true, 0.05)]
    [InlineData("0,03", 0.01, 20.0, true, 0.03)]
    [InlineData("8.5", 0.01, 20.0, true, 8.5)]
    [InlineData("0.0001", 0.01, 20.0, true, 0.01)]
    [InlineData("99999", 0.01, 20.0, true, 20.0)]
    [InlineData("-45.5", -90.0, 0.0, true, -45.5)]
    [InlineData("-999", -90.0, 0.0, true, -90.0)]
    [InlineData("120", 1.0, 120.0, false, 120.0)]
    [InlineData("abc4.25def", 0.01, 20.0, true, 4.25)]
    public void TryParseClamped_ValidInputs_ShouldParseAndClamp(
        string raw, double min, double max, bool allowDecimal, double expected)
    {
        NumericInputSanitizer.TryParseClamped(raw, min, max, allowDecimal, out double parsed).Should().BeTrue();
        parsed.Should().BeApproximately(expected, 1e-6);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("-")]
    [InlineData(".")]
    [InlineData("-.")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void TryParseClamped_InvalidOrIncompleteInputs_ShouldReturnFalse(string raw)
    {
        NumericInputSanitizer.TryParseClamped(raw, -100, 100, true, out _).Should().BeFalse();
    }

    [Fact]
    public void FormatValue_ShouldHandleNaNAndInfinitySafely()
    {
        NumericInputSanitizer.FormatValue(1.256, 2).Should().Be("1.26");
        NumericInputSanitizer.FormatValue(42.4, 0).Should().Be("42");
        NumericInputSanitizer.FormatValue(double.NaN, 2).Should().Be("0.00");
        NumericInputSanitizer.FormatValue(double.PositiveInfinity, 1).Should().Be("0.0");
    }
}
