namespace Texnomic.Types.Extensions.Tests;

public class HexParsingTests
{
    [Theory]
    [InlineData("0xdeadbeef", new byte[] { 0xde, 0xad, 0xbe, 0xef })]
    [InlineData("0x0", new byte[] { 0x00 })]
    [InlineData("0x1", new byte[] { 0x01 })]
    [InlineData("0xabc", new byte[] { 0x0a, 0xbc })]
    public void HexToBytes_RoundTripsCorrectly(string Input, byte[] Expected)
    {
        var Actual = Input.HexToBytes();
        Assert.Equal(Expected, Actual);
    }

    [Theory]
    [InlineData("0x0", 0u)]
    [InlineData("0x1", 1u)]
    [InlineData("0xff", 255u)]
    [InlineData("0xffffffff", uint.MaxValue)]
    public void HexToUInt32_DecodesUnsigned(string Input, uint Expected)
    {
        Assert.Equal(Expected, Input.HexToUInt32());
    }

    [Theory]
    [InlineData("0x0", 0UL)]
    [InlineData("0xffffffffffffffff", ulong.MaxValue)]
    public void HexToUInt64_DecodesUnsigned(string Input, ulong Expected)
    {
        Assert.Equal(Expected, Input.HexToUInt64());
    }

    [Fact]
    public void HexToUInt256_DecodesMaxUInt256()
    {
        var Hex = "0x" + new string('f', 64);
        var Expected = (BigInteger.One << 256) - 1;
        Assert.Equal(Expected, Hex.HexToUInt256());
    }

    [Theory]
    [InlineData("0xabc", "abc")]
    [InlineData("abc", "abc")]
    [InlineData("", "")]
    public void RemoveHexPrefix_Strips0x(string Input, string Expected)
    {
        Assert.Equal(Expected, Input.RemoveHexPrefix());
    }
}
