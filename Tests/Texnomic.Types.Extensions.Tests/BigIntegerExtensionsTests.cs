namespace Texnomic.Types.Extensions.Tests;

public sealed class BigIntegerExtensionsTests
{
    [Theory(DisplayName = "AsHex Writes Zero As A Single Zero Digit And Strips Leading Zeros From The Rest.")]
    [InlineData("0", true, "0x0")]
    [InlineData("0", false, "0")]
    [InlineData("1", true, "0x1")]
    [InlineData("255", true, "0xff")]
    [InlineData("255", false, "ff")]
    [InlineData("1000000000000000000", true, "0xde0b6b3a7640000")]
    public void AsHexQuantity(string Number, bool Prefixed, string Expected)
    {
        // Arrange
        var Value = BigInteger.Parse(Number, CultureInfo.InvariantCulture);

        // Act
        var Hex = Value.AsHex(Prefixed);

        // Assert
        Assert.Equal(Expected, Hex);
    }

    [Fact(DisplayName = "Pinned: AsHex Writes The Magnitude Of A Negative Value Without A Sign.")]
    public void AsHexNegative()
    {
        // Arrange: unchanged behaviour, pinned so a change is noticed.
        var Value = new BigInteger(-255);

        // Assert
        Assert.Equal("0xff", Value.AsHex());
    }
}
