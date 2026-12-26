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

    [Theory(DisplayName = "Awaiting Ruling: ToBytes Then ToInt256 Does Not Round-Trip A Negative Value Shorter Than 32 Bytes.")]
    [InlineData("0", "00", "0", "0")]
    [InlineData("255", "ff", "255", "-1")]
    [InlineData("-1", "ff", "255", "-1")]
    [InlineData("-128", "80", "128", "-128")]
    [InlineData("-129", "ff7f", "65407", "-129")]
    [InlineData("-2147483648", "80000000", "2147483648", "-2147483648")]
    [InlineData("57896044618658097711785492504343953926634992332820282019728792003956564819967", "7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "57896044618658097711785492504343953926634992332820282019728792003956564819967", "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("-57896044618658097711785492504343953926634992332820282019728792003956564819968", "8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    public void ToBytesToInt256RoundTrip(string Number, string ExpectedBytes, string ExpectedBack, string ExpectedUnderPreviousRule)
    {
        // Arrange: this pins a fact, not a decision. ToBytes writes a non-negative value as
        // unsigned bytes and a negative one as minimal two's complement, so -1 and 255 are both
        // the single byte 0xff and no reader can tell them apart. Under the current rule
        // (zero-extend to 256 bits) 255 survives and -1 comes back as 255. Under the previous
        // rule (sign at the input's own length) -1 survived and 255 came back as -1. Which
        // rule, and whether the write side should change, awaits the maintainer's ruling; see
        // docs/decisions/0002-uint256-helpers.md.
        var Value = BigInteger.Parse(Number, CultureInfo.InvariantCulture);

        // Act
        var BigEndian = Value.ToBytes();

        var LittleEndian = Value.ToBytes(IsBigEndian: false);

        var Back = BigEndian.ToInt256();

        var BackLittleEndian = LittleEndian.ToInt256(IsBigEndian: false);

        // What the previous rule returned: the sign taken at the input's own length.
        var PreviousRule = new BigInteger(BigEndian, isUnsigned: false, isBigEndian: true);

        // Assert
        Assert.Equal(Convert.FromHexString(ExpectedBytes), BigEndian);

        Assert.Equal(BigEndian.Reverse(), LittleEndian);

        Assert.Equal(BigInteger.Parse(ExpectedBack, CultureInfo.InvariantCulture), Back);

        Assert.Equal(Back, BackLittleEndian);

        Assert.Equal(BigInteger.Parse(ExpectedUnderPreviousRule, CultureInfo.InvariantCulture), PreviousRule);
    }
}
