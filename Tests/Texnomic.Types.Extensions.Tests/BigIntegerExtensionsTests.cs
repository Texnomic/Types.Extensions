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

    [Theory(DisplayName = "Pinned: ToBytes Then ToInt256 Does Not Round-Trip A Negative Value Shorter Than 32 Bytes.")]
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
        // Arrange: ToBytes is unchanged by ruling. It writes a non-negative value as unsigned
        // bytes and a negative one as minimal two's complement, so -1 and 255 are both the
        // single byte 0xff and no reader can tell them apart. ToInt256 reads a full 256-bit
        // word (ruling of 2026-12-26), so 255 survives and -1 comes back as 255. A signed value
        // is written with ToInt256Bytes instead, which round-trips; see the tests below. The
        // last column is what the rule before that ruling returned.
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

    [Theory(DisplayName = "ToInt256Bytes Then ToInt256 Round-Trips Every Signed Word In Both Byte Orders.")]
    [InlineData("0", "0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("255", "00000000000000000000000000000000000000000000000000000000000000ff")]
    [InlineData("-1", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    [InlineData("-128", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff80")]
    [InlineData("-129", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f")]
    [InlineData("-2147483648", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffff80000000")]
    [InlineData("57896044618658097711785492504343953926634992332820282019728792003956564819967", "7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    [InlineData("-57896044618658097711785492504343953926634992332820282019728792003956564819968", "8000000000000000000000000000000000000000000000000000000000000000")]
    public void ToInt256BytesRoundTrip(string Number, string ExpectedWord)
    {
        // Arrange: the same values as the pinned table above; here -1 and 255 are different words.
        var Value = BigInteger.Parse(Number, CultureInfo.InvariantCulture);

        // Act
        var BigEndian = Value.ToInt256Bytes();

        var LittleEndian = Value.ToInt256Bytes(IsBigEndian: false);

        // Assert
        Assert.Equal(Convert.FromHexString(ExpectedWord), BigEndian);

        Assert.Equal(BigEndian.Reverse(), LittleEndian);

        Assert.Equal(Value, BigEndian.ToInt256());

        Assert.Equal(Value, LittleEndian.ToInt256(IsBigEndian: false));

        Assert.Equal($"0x{ExpectedWord}", Value.AsInt256Hex());

        Assert.Equal(ExpectedWord, Value.AsInt256Hex(Prefixed: false));
    }

    [Fact(DisplayName = "ToInt256Bytes Then ToInt256 Round-Trips Random Signed Words.")]
    public void ToInt256BytesRandomRoundTrip()
    {
        // Arrange: 5,000 values of random length up to 32 bytes, read as signed, from a fixed seed.
        var Random = new Random(20261226);

        Span<byte> Destination = stackalloc byte[32];

        for (var Iteration = 0; Iteration < 5000; Iteration++)
        {
            var Source = new byte[Random.Next(1, 33)];

            Random.NextBytes(Source);

            var Value = new BigInteger(Source, isUnsigned: false, isBigEndian: true);

            // Act
            var BigEndian = Value.ToInt256Bytes().ToInt256();

            var LittleEndian = Value.ToInt256Bytes(IsBigEndian: false).ToInt256(IsBigEndian: false);

            var Written = Value.TryWriteInt256Bytes(Destination, out var BytesWritten);

            var FromSpan = ((ReadOnlySpan<byte>)Destination).ToInt256();

            // Assert
            if (BigEndian != Value || LittleEndian != Value || FromSpan != Value || Written is false || BytesWritten is not 32)
                Assert.Fail($"{Value} did not round-trip as a signed word.");
        }
    }

    [Theory(DisplayName = "The Signed Word Writers Reject A Value Outside Minus 2^255 To 2^255 Minus One.")]
    [InlineData("57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("-57896044618658097711785492504343953926634992332820282019728792003956564819969")]
    [InlineData("115792089237316195423570985008687907853269984665640564039457584007913129639935")]
    public void ToInt256BytesOutOfRange(string Number)
    {
        // Arrange: 2^255, -2^255 - 1, and 2^256 - 1, which is a valid unsigned word but not a signed one.
        var Value = BigInteger.Parse(Number, CultureInfo.InvariantCulture);

        var Destination = new byte[32];

        // Assert
        Assert.Throws<OverflowException>(() => Value.ToInt256Bytes());

        Assert.Throws<OverflowException>(() => Value.TryWriteInt256Bytes(Destination, out _));

        Assert.Throws<OverflowException>(() => Value.AsInt256Hex());
    }

    [Theory(DisplayName = "TryWriteInt256Bytes Rejects An Out-Of-Range Value Even When The Buffer Is Too Short.")]
    [InlineData(0)]
    [InlineData(31)]
    public void TryWriteInt256BytesOutOfRangeShortBuffer(int Length)
    {
        // Arrange: 2^255 is one past the largest signed word. The range is checked before the
        // buffer, so the answer does not depend on the buffer's length.
        var Value = BigInteger.One << 255;

        var Destination = new byte[Length];

        // Assert
        Assert.Throws<OverflowException>(() => Value.TryWriteInt256Bytes(Destination, out _));
    }

    [Fact(DisplayName = "TryWriteInt256Bytes Writes 32 Bytes, Leaves The Rest Alone, And Fails On A Short Buffer.")]
    public void TryWriteInt256BytesBuffer()
    {
        // Arrange
        var Roomy = Enumerable.Repeat((byte)0xaa, 34).ToArray();

        var Tight = new byte[31];

        // Act
        var Written = BigInteger.MinusOne.TryWriteInt256Bytes(Roomy, out var BytesWritten);

        var Refused = BigInteger.MinusOne.TryWriteInt256Bytes(Tight, out var NotWritten);

        // Assert
        Assert.True(Written);

        Assert.Equal(32, BytesWritten);

        Assert.Equal(Enumerable.Repeat((byte)0xff, 32), Roomy[..32]);

        Assert.Equal([0xaa, 0xaa], Roomy[32..]);

        Assert.False(Refused);

        Assert.Equal(0, NotWritten);
    }

    [Fact(DisplayName = "The Signed Word Writers And Int256 Agree Byte For Byte.")]
    public void SignedWordWritersAgreeWithInt256()
    {
        // Arrange
        var Random = new Random(4101);

        for (var Iteration = 0; Iteration < 2000; Iteration++)
        {
            var Source = new byte[Random.Next(1, 33)];

            Random.NextBytes(Source);

            var Number = new BigInteger(Source, isUnsigned: false, isBigEndian: true);

            var Word = Int256.FromBigInteger(Number);

            // Assert
            Assert.Equal(Word.ToBytes(), Number.ToInt256Bytes());

            Assert.Equal(Word.ToBytes().Reverse(), Number.ToInt256Bytes(IsBigEndian: false));

            Assert.Equal(Word.AsHex(), Number.AsInt256Hex());

            Assert.Equal(Word, Number.ToInt256Bytes().ToInt256());
        }
    }
}
