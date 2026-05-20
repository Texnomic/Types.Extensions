namespace Texnomic.Types.Extensions.Tests;

public class EndiannessTests
{
    [Fact]
    public void Int32_RoundTripsBigEndian()
    {
        const int Value = 0x12345678;
        var Bytes = Value.ToBytes(IsBigEndian: true);
        Assert.Equal(new byte[] { 0x12, 0x34, 0x56, 0x78 }, Bytes);
        Assert.Equal(Value, Bytes.ToInt32(IsBigEndian: true));
    }

    [Fact]
    public void Int32_RoundTripsLittleEndian()
    {
        const int Value = 0x12345678;
        var Bytes = Value.ToBytes(IsBigEndian: false);
        Assert.Equal(new byte[] { 0x78, 0x56, 0x34, 0x12 }, Bytes);
    }

    [Fact]
    public void Int64_RoundTripsBigEndian()
    {
        const long Value = 0x0102030405060708L;
        var Bytes = Value.ToBytes(IsBigEndian: true);
        Assert.Equal(new byte[] { 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 }, Bytes);
        Assert.Equal(Value, Bytes.ToInt64(IsBigEndian: true));
    }

    [Fact]
    public void Int32_TryWriteBytes_WritesBigEndianAndReportsFour()
    {
        Span<byte> Destination = stackalloc byte[8];
        var Ok = 0x12345678.TryWriteBytes(Destination, out var Written);
        Assert.True(Ok);
        Assert.Equal(4, Written);
        Assert.Equal(new byte[] { 0x12, 0x34, 0x56, 0x78, 0, 0, 0, 0 }, Destination.ToArray());
    }

    [Fact]
    public void Int32_TryWriteBytes_FailsWhenBufferTooSmall()
    {
        Span<byte> Tiny = stackalloc byte[3];
        var Ok = 0x12345678.TryWriteBytes(Tiny, out var Written);
        Assert.False(Ok);
        Assert.Equal(0, Written);
    }

    [Fact]
    public void UInt64_RoundTripsBigEndian()
    {
        const ulong Value = ulong.MaxValue;
        var Bytes = Value.ToBytes(IsBigEndian: true);
        Assert.Equal(ulong.MaxValue, Bytes.ToUInt64(IsBigEndian: true));
    }
}
