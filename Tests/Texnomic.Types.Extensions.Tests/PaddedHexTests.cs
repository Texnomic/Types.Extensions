namespace Texnomic.Types.Extensions.Tests;

public class PaddedHexTests
{
    [Fact]
    public void BigInteger_AsPaddedHex_PadsToBytes32()
    {
        var Value = BigInteger.One;
        var Hex = Value.AsPaddedHex(Width: 32);
        Assert.Equal("0x" + new string('0', 63) + "1", Hex);
    }

    [Fact]
    public void BigInteger_AsPaddedHex_HandlesZero()
    {
        var Hex = BigInteger.Zero.AsPaddedHex(Width: 32);
        Assert.Equal("0x" + new string('0', 64), Hex);
    }

    [Fact]
    public void BigInteger_AsPaddedHex_ThrowsWhenTooLarge()
    {
        var Value = BigInteger.One << 64;
        Assert.Throws<ArgumentOutOfRangeException>(() => Value.AsPaddedHex(Width: 8));
    }

    [Fact]
    public void ByteArray_AsPaddedHex_PreservesLeadingZeros()
    {
        var Bytes = new byte[] { 0xab };
        var Hex = Bytes.AsPaddedHex(Width: 4);
        Assert.Equal("0x000000ab", Hex);
    }

    [Fact]
    public void ByteArray_AsPaddedHex_NoPrefixOption()
    {
        var Bytes = new byte[] { 0xab };
        var Hex = Bytes.AsPaddedHex(Width: 4, Prefixed: false);
        Assert.Equal("000000ab", Hex);
    }

    [Fact]
    public void ByteArray_AsPaddedHex_ExactWidthIsUnchanged()
    {
        var Bytes = new byte[] { 0xde, 0xad, 0xbe, 0xef };
        var Hex = Bytes.AsPaddedHex(Width: 4);
        Assert.Equal("0xdeadbeef", Hex);
    }

    [Fact]
    public void ByteArray_AsPaddedHex_ThrowsWhenInputExceedsWidth()
    {
        var Bytes = new byte[] { 1, 2, 3, 4, 5 };
        Assert.Throws<ArgumentOutOfRangeException>(() => Bytes.AsPaddedHex(Width: 4));
    }
}
