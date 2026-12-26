namespace Texnomic.Types.Extensions.Tests;

public sealed partial class UInt256Tests
{
    [Theory(DisplayName = "Bytes Round-Trip As Exactly 32 Big-Endian Bytes.")]
    [MemberData(nameof(Edges))]
    public void BytesRoundTrip(string Value)
    {
        // Arrange
        var Expected = new byte[32];

        var Minimal = Number(Value).ToByteArray(isUnsigned: true, isBigEndian: true);

        Minimal.CopyTo(Expected, 32 - Minimal.Length);

        // Act
        var Bytes = Word(Value).ToBytes();

        var Back = new UInt256(Bytes);

        // Assert
        Assert.Equal(Expected, Bytes);

        Assert.Equal(Word(Value), Back);
    }

    [Fact(DisplayName = "Short Input Is Left-Padded With Zeros.")]
    public void ShortBytesPadded()
    {
        // Arrange
        byte[] Bytes = [0x01, 0x02];

        // Act
        var Value = new UInt256(Bytes);

        // Assert
        Assert.Equal(new UInt256(0x0102), Value);
    }

    [Fact(DisplayName = "Empty Input Is Zero.")]
    public void EmptyBytesZero()
    {
        // Act
        var Value = new UInt256(ReadOnlySpan<byte>.Empty);

        // Assert
        Assert.Equal(UInt256.Zero, Value);
    }

    [Fact(DisplayName = "A Transaction Hash Keeps Every Byte In Place.")]
    public void TransactionHashBytes()
    {
        // Arrange: the hash of the first Ethereum transaction, in block 46147.
        var Hash = Convert.FromHexString("5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060");

        // Act
        var Value = new UInt256(Hash);

        // Assert
        Assert.Equal(Hash, Value.ToBytes());

        Assert.Equal(0x5c, Value.GetByte(0));

        Assert.Equal(0x60, Value.GetByte(31));
    }

    [Fact(DisplayName = "Input Longer Than 32 Bytes Is Rejected.")]
    public void LongBytesRejected()
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => new UInt256(Bytes));
    }

    [Fact(DisplayName = "TryWriteBytes Writes 32 Bytes And Leaves The Rest Of The Buffer Alone.")]
    public void TryWriteBytesExact()
    {
        // Arrange
        Span<byte> Destination = stackalloc byte[34];

        Destination.Fill(0xaa);

        // Act
        var Written = new UInt256(0x0102).TryWriteBytes(Destination, out var BytesWritten);

        // Assert
        Assert.True(Written);

        Assert.Equal(32, BytesWritten);

        Assert.Equal(0, Destination[..30].IndexOfAnyExcept((byte)0) + 1);

        Assert.Equal(0x01, Destination[30]);

        Assert.Equal(0x02, Destination[31]);

        Assert.Equal(0xaa, Destination[32]);

        Assert.Equal(0xaa, Destination[33]);
    }

    [Fact(DisplayName = "TryWriteBytes Fails On A Buffer Shorter Than 32 Bytes.")]
    public void TryWriteBytesTooSmall()
    {
        // Arrange
        Span<byte> Destination = stackalloc byte[31];

        // Act
        var Written = UInt256.MaxValue.TryWriteBytes(Destination, out var BytesWritten);

        // Assert
        Assert.False(Written);

        Assert.Equal(0, BytesWritten);

        Assert.Equal(-1, Destination.IndexOfAnyExcept((byte)0));
    }

    [Theory(DisplayName = "Little-Endian Bytes Round-Trip.")]
    [MemberData(nameof(Edges))]
    public void LittleEndianRoundTrip(string Value)
    {
        // Arrange
        var Expected = Word(Value).ToBytes();

        Array.Reverse(Expected);

        var Destination = new byte[32];

        // Act
        var Written = Word(Value).TryWriteLittleEndian(Destination, out var BytesWritten);

        var Read = UInt256.TryReadLittleEndian(Destination, isUnsigned: true, out var Back);

        // Assert
        Assert.True(Written);

        Assert.Equal(32, BytesWritten);

        Assert.Equal(Expected, Destination);

        Assert.True(Read);

        Assert.Equal(Word(Value), Back);
    }

    [Fact(DisplayName = "TryReadBigEndian Accepts Longer Input Only When The Extra Bytes Are Zero.")]
    public void TryReadBigEndianLong()
    {
        // Arrange
        var Padded = new byte[40];

        Padded[39] = 0x2a;

        var Overflowing = new byte[33];

        Overflowing[0] = 0x01;

        // Act
        var PaddedRead = UInt256.TryReadBigEndian(Padded, isUnsigned: true, out var Value);

        var OverflowingRead = UInt256.TryReadBigEndian(Overflowing, isUnsigned: true, out _);

        // Assert
        Assert.True(PaddedRead);

        Assert.Equal(new UInt256(0x2a), Value);

        Assert.False(OverflowingRead);
    }

    [Fact(DisplayName = "TryRead Rejects A Negative Signed Input.")]
    public void TryReadNegative()
    {
        // Arrange: 0xff is 255 unsigned and -1 signed, in either byte order.
        byte[] Bytes = [0xff];

        // Assert
        Assert.True(UInt256.TryReadBigEndian(Bytes, isUnsigned: true, out var Unsigned));

        Assert.Equal(new UInt256(255), Unsigned);

        Assert.False(UInt256.TryReadBigEndian(Bytes, isUnsigned: false, out _));

        Assert.False(UInt256.TryReadLittleEndian(Bytes, isUnsigned: false, out _));
    }

    [Theory(DisplayName = "BigInteger Round-Trips Without Loss.")]
    [MemberData(nameof(Edges))]
    public void BigIntegerRoundTrip(string Value)
    {
        // Arrange
        var Expected = Number(Value);

        // Act
        var Converted = UInt256.FromBigInteger(Expected);

        BigInteger Implicit = Converted;

        var Explicit = (UInt256)Expected;

        // Assert
        Assert.Equal(Expected, Converted.ToBigInteger());

        Assert.Equal(Expected, Implicit);

        Assert.Equal(Converted, Explicit);
    }

    [Fact(DisplayName = "FromBigInteger Rejects Negative And Oversized Values.")]
    public void BigIntegerOutOfRange()
    {
        // Assert
        Assert.Throws<OverflowException>(() => UInt256.FromBigInteger(BigInteger.MinusOne));

        Assert.Throws<OverflowException>(() => UInt256.FromBigInteger(Modulus));

        Assert.Throws<OverflowException>(() => (UInt256)Modulus);
    }

    [Fact(DisplayName = "Integer Conversions Widen Exactly And The Named Members Narrow By Truncation.")]
    public void IntegerConversions()
    {
        // Arrange
        var Wide = (UInt128.One << 100) + 5;

        var Value = Word(Modulus - 1);

        // Act
        UInt256 FromUInt64 = ulong.MaxValue;

        UInt256 FromUInt128 = Wide;

        // Assert
        Assert.Equal(new BigInteger(ulong.MaxValue), FromUInt64.ToBigInteger());

        Assert.Equal((BigInteger)Wide, FromUInt128.ToBigInteger());

        Assert.Equal(FromUInt64, UInt256.FromUInt64(ulong.MaxValue));

        Assert.Equal(FromUInt128, UInt256.FromUInt128(Wide));

        Assert.Equal(ulong.MaxValue, Value.ToUInt64());

        Assert.Equal(UInt128.MaxValue, Value.ToUInt128());

        Assert.Equal(5UL, FromUInt128.ToUInt64());

        Assert.Equal(Wide, FromUInt128.ToUInt128());
    }

    [Fact(DisplayName = "Limb And Half Constructors Place Bits Least Significant First.")]
    public void LimbConstructors()
    {
        // Arrange
        var Expected = (new BigInteger(4) << 192) + (new BigInteger(3) << 128) + (new BigInteger(2) << 64) + 1;

        // Act
        var FromLimbs = new UInt256(1, 2, 3, 4);

        var FromHalves = new UInt256(Upper: (new UInt128(4, 3)), Lower: new UInt128(2, 1));

        // Assert
        Assert.Equal(Expected, FromLimbs.ToBigInteger());

        Assert.Equal(FromLimbs, FromHalves);
    }

    [Fact(DisplayName = "Constants Hold Their Documented Values.")]
    public void Constants()
    {
        // Assert
        Assert.Equal(BigInteger.Zero, UInt256.Zero.ToBigInteger());

        Assert.Equal(BigInteger.One, UInt256.One.ToBigInteger());

        Assert.Equal(Modulus - 1, UInt256.MaxValue.ToBigInteger());

        Assert.Equal(BigInteger.Zero, UInt256.MinValue.ToBigInteger());

        Assert.Equal(32, UInt256.Size);
    }

    [Fact(DisplayName = "Narrowing Casts Throw In Either Context Where The Named Members Truncate.")]
    public void CheckedNarrowing()
    {
        // Arrange
        var BeyondUInt64 = Word(BigInteger.One << 64);

        var BeyondUInt128 = Word(BigInteger.One << 128);

        var Fits = new UInt256(ulong.MaxValue);

        // Assert
        Assert.Throws<OverflowException>(() => checked((ulong)BeyondUInt64));

        Assert.Throws<OverflowException>(() => checked((UInt128)BeyondUInt128));

        Assert.Throws<OverflowException>(() => unchecked((ulong)BeyondUInt64));

        Assert.Throws<OverflowException>(() => unchecked((UInt128)BeyondUInt128));

        Assert.Equal(0UL, BeyondUInt64.ToUInt64());

        Assert.Equal(UInt128.Zero, BeyondUInt128.ToUInt128());

        Assert.Equal(ulong.MaxValue, unchecked((ulong)Fits));

        Assert.Equal(ulong.MaxValue, checked((ulong)Fits));

        Assert.Equal(UInt128.One << 64, checked((UInt128)BeyondUInt64));
    }

    [Fact(DisplayName = "TryReadLittleEndian Accepts Longer Input Only When The Extra Bytes Are Zero.")]
    public void TryReadLittleEndianLong()
    {
        // Arrange: in little-endian order the extra bytes are the ones after the first 32.
        var Padded = new byte[40];

        Padded[0] = 0x2a;

        Padded[31] = 0x80;

        var Overflowing = new byte[33];

        Overflowing[32] = 0x01;

        // Act
        var PaddedRead = UInt256.TryReadLittleEndian(Padded, isUnsigned: true, out var Value);

        var SignedRead = UInt256.TryReadLittleEndian(Padded, isUnsigned: false, out var SignedValue);

        var OverflowingRead = UInt256.TryReadLittleEndian(Overflowing, isUnsigned: true, out var Rejected);

        // Assert
        Assert.True(PaddedRead);

        Assert.Equal(Word(SignBit + 0x2a), Value);

        Assert.True(SignedRead);

        Assert.Equal(Value, SignedValue);

        Assert.False(OverflowingRead);

        Assert.Equal(UInt256.Zero, Rejected);
    }

    [Fact(DisplayName = "TryReadBigEndian Reads A Positive Signed Input Longer Than 32 Bytes.")]
    public void TryReadBigEndianLongSigned()
    {
        // Arrange: 33 bytes whose leading byte is zero, so the 256-bit value with its top bit
        // set is positive as a signed number.
        var Bytes = new byte[33];

        Bytes[1] = 0x80;

        Bytes[32] = 0x01;

        // Act
        var Read = UInt256.TryReadBigEndian(Bytes, isUnsigned: false, out var Value);

        // Assert
        Assert.True(Read);

        Assert.Equal(Word(SignBit + 1), Value);
    }

    [Fact(DisplayName = "The Struct Is Exactly 32 Bytes.")]
    public void StructSize()
    {
        // Assert: four 64-bit limbs and nothing else, so arrays and spans of words are dense.
        Assert.Equal(32, Unsafe.SizeOf<UInt256>());
    }

    [Theory(DisplayName = "ToInt32Saturating Keeps Values That Fit And Gives The Largest Int For The Rest.")]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("ff", 255)]
    [InlineData("100", 256)]
    [InlineData("7ffffffe", int.MaxValue - 1)]
    [InlineData("7fffffff", int.MaxValue)]
    [InlineData("80000000", int.MaxValue)]
    [InlineData("ffffffff", int.MaxValue)]
    [InlineData("100000000", int.MaxValue)]
    [InlineData("ffffffffffffffff", int.MaxValue)]
    [InlineData("10000000000000000", int.MaxValue)]
    [InlineData("10000000000000001", int.MaxValue)]
    [InlineData("100000000000000000000000000000000", int.MaxValue)]
    [InlineData("1000000000000000000000000000000000000000000000000", int.MaxValue)]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", int.MaxValue)]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", int.MaxValue)]
    public void ToInt32SaturatingBoundaries(string Value, int Expected)
    {
        // Act
        var Converted = Word(Value).ToInt32Saturating();

        // Assert
        Assert.Equal(Expected, Converted);
    }

    [Theory(DisplayName = "ToInt32Saturating Is Never Negative And Never Below The Value.")]
    [MemberData(nameof(Edges))]
    public void ToInt32SaturatingBounds(string Value)
    {
        // Arrange
        var Expected = BigInteger.Min(Number(Value), int.MaxValue);

        // Act
        var Converted = Word(Value).ToInt32Saturating();

        // Assert
        Assert.Equal(Expected, new BigInteger(Converted));
    }

    [Theory(DisplayName = "AsHex Writes The Same Text As BigInteger AsHex.")]
    [MemberData(nameof(Edges))]
    public void AsHexMatchesBigInteger(string Value)
    {
        // Arrange
        var Oracle = Number(Value);

        // Act
        var Prefixed = Word(Value).AsHex();

        var Bare = Word(Value).AsHex(Prefixed: false);

        // Assert
        Assert.Equal(Oracle.AsHex(), Prefixed);

        Assert.Equal(Oracle.AsHex(Prefixed: false), Bare);

        Assert.Equal(Word(Value).ToString(), Prefixed);
    }

    [Theory(DisplayName = "AsPaddedHex Writes The Same Text As BigInteger AsPaddedHex At Full Width.")]
    [MemberData(nameof(Edges))]
    public void AsPaddedHexMatchesBigInteger(string Value)
    {
        // Arrange
        var Oracle = Number(Value);

        // Act
        var Prefixed = Word(Value).AsPaddedHex(Width: 32);

        var Bare = Word(Value).AsPaddedHex(Width: 32, Prefixed: false);

        // Assert
        Assert.Equal(Oracle.AsPaddedHex(Width: 32), Prefixed);

        Assert.Equal(Oracle.AsPaddedHex(Width: 32, Prefixed: false), Bare);

        Assert.Equal(64, Bare.Length);
    }

    [Fact(DisplayName = "AsPaddedHex Pads An Address To 20 Bytes And Rejects A Width That Is Too Narrow.")]
    public void AsPaddedHexWidth()
    {
        // Arrange: the zero-padded form of the address 0x...dead, and a value of 21 bytes.
        var Address = new UInt256(0xdead);

        var Wide = Word(BigInteger.One << 160);

        // Assert
        Assert.Equal($"0x{new string('0', 36)}dead", Address.AsPaddedHex(Width: 20));

        Assert.Throws<ArgumentOutOfRangeException>(() => Wide.AsPaddedHex(Width: 20));
    }

    [Fact(DisplayName = "Smaller Unsigned Types Convert Implicitly.")]
    public void ImplicitFromUnsigned()
    {
        // Arrange
        byte Small = 0xff;

        ushort Medium = 0xffff;

        var Large = uint.MaxValue;

        // Act
        UInt256 FromByte = Small;

        UInt256 FromUInt16 = Medium;

        UInt256 FromUInt32 = Large;

        // Assert
        Assert.Equal(new UInt256(0xff), FromByte);

        Assert.Equal(new UInt256(0xffff), FromUInt16);

        Assert.Equal(new UInt256(0xffffffff), FromUInt32);
    }

    [Fact(DisplayName = "FromInt64 Converts A Signed Integer That Is Not Negative.")]
    public void FromInt64NonNegative()
    {
        // Arrange
        var Count = 42;

        // Act
        var FromInt32 = UInt256.FromInt64(Count);

        var FromInt64 = UInt256.FromInt64(long.MaxValue);

        // Assert
        Assert.Equal(new UInt256(42), FromInt32);

        Assert.Equal(new UInt256((ulong)long.MaxValue), FromInt64);
    }

    [Theory(DisplayName = "FromInt64 Rejects A Negative Value Instead Of Wrapping It.")]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void FromInt64Negative(long Value)
    {
        // Assert
        Assert.Throws<OverflowException>(() => UInt256.FromInt64(Value));
    }

    [Fact(DisplayName = "Casts From Every Unsigned Type And From Char Compile And Keep The Value.")]
    public void CastsFromUnsigned()
    {
        // Arrange: these casts must stay unambiguous. An explicit operator from int or long
        // would make each of them a compile error (CS0457), which is why there is none.
        byte Small = 0xff;

        ushort Medium = 0xffff;

        var Large = uint.MaxValue;

        var Largest = ulong.MaxValue;

        var Letter = 'A';

        // Act
        var FromByte = (UInt256)Small;

        var FromUInt16 = (UInt256)Medium;

        var FromUInt32 = (UInt256)Large;

        var FromUInt64 = (UInt256)Largest;

        var FromChar = (UInt256)Letter;

        UInt256 AssignedChar = Letter;

        // Assert
        Assert.Equal(new UInt256(0xff), FromByte);

        Assert.Equal(new UInt256(0xffff), FromUInt16);

        Assert.Equal(new UInt256(0xffffffff), FromUInt32);

        Assert.Equal(new UInt256(ulong.MaxValue), FromUInt64);

        Assert.Equal(new UInt256(65), FromChar);

        Assert.Equal(FromChar, AssignedChar);
    }

    [Fact(DisplayName = "Literals Convert, Add And Compare Without A Cast.")]
    public void LiteralsConvert()
    {
        // Arrange
        UInt256 FromLiteral = 5;

        UInt256 FromUnsignedLiteral = 5u;

        var Cast = (UInt256)5;

        var CastLong = (UInt256)5L;

        // Act
        var Sum = FromLiteral + 1;

        var SumUnsigned = FromLiteral + 1u;

        // Assert
        Assert.Equal(new UInt256(5), FromLiteral);

        Assert.Equal(FromLiteral, FromUnsignedLiteral);

        Assert.Equal(FromLiteral, Cast);

        Assert.Equal(FromLiteral, CastLong);

        Assert.Equal(new UInt256(6), Sum);

        Assert.Equal(Sum, SumUnsigned);

        Assert.True(FromLiteral > 4u);

        Assert.False(FromLiteral == 0);
    }

    [Theory(DisplayName = "TryToInt32 Reports Whether The Value Fits Instead Of Saturating.")]
    [InlineData("0", true, 0)]
    [InlineData("ff", true, 255)]
    [InlineData("7fffffff", true, int.MaxValue)]
    [InlineData("80000000", false, 0)]
    [InlineData("10000000000000001", false, 0)]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", false, 0)]
    public void TryToInt32Boundaries(string Value, bool Fits, int Expected)
    {
        // Act
        var Converted = Word(Value).TryToInt32(out var Result);

        // Assert
        Assert.Equal(Fits, Converted);

        Assert.Equal(Expected, Result);
    }

    [Theory(DisplayName = "TryToInt64 Reports Whether The Value Fits.")]
    [InlineData("0", true, 0L)]
    [InlineData("7fffffffffffffff", true, long.MaxValue)]
    [InlineData("8000000000000000", false, 0L)]
    [InlineData("10000000000000000", false, 0L)]
    public void TryToInt64Boundaries(string Value, bool Fits, long Expected)
    {
        // Act
        var Converted = Word(Value).TryToInt64(out var Result);

        // Assert
        Assert.Equal(Fits, Converted);

        Assert.Equal(Expected, Result);
    }

    [Theory(DisplayName = "TryToUInt64 Reports Whether The Value Fits.")]
    [InlineData("0", true, 0UL)]
    [InlineData("ffffffffffffffff", true, ulong.MaxValue)]
    [InlineData("10000000000000000", false, 0UL)]
    [InlineData("10000000000000001", false, 0UL)]
    public void TryToUInt64Boundaries(string Value, bool Fits, ulong Expected)
    {
        // Act
        var Converted = Word(Value).TryToUInt64(out var Result);

        // Assert
        Assert.Equal(Fits, Converted);

        Assert.Equal(Expected, Result);
    }

    [Theory(DisplayName = "IsSignBitSet And ToSignedBigInteger Read The Word As 256-Bit Two's Complement.")]
    [MemberData(nameof(Edges))]
    public void SignedView(string Value)
    {
        // Arrange
        var Expected = Signed(Number(Value));

        // Act
        var IsSignBitSet = Word(Value).IsSignBitSet;

        var View = Word(Value).ToSignedBigInteger();

        // Assert
        Assert.Equal(Expected.Sign < 0, IsSignBitSet);

        Assert.Equal(Expected, View);
    }

    [Fact(DisplayName = "The Signed View Runs From Minus 2^255 To 2^255 Minus One.")]
    public void SignedViewRange()
    {
        // Assert
        Assert.Equal(BigInteger.MinusOne, UInt256.MaxValue.ToSignedBigInteger());

        Assert.Equal(-SignBit, Word(SignBit).ToSignedBigInteger());

        Assert.Equal(SignBit - 1, Word(SignBit - 1).ToSignedBigInteger());
    }

    [Fact(DisplayName = "Without A Provider, Decimal Formatting And Parsing Use The Invariant Culture Whatever The Current Culture Is.")]
    public void InvariantWithoutProvider()
    {
        // Arrange: a culture whose group separator and positive sign are not the invariant ones.
        var Odd = (CultureInfo)CultureInfo.InvariantCulture.Clone();

        Odd.NumberFormat.NumberGroupSeparator = "_";

        Odd.NumberFormat.PositiveSign = "p";

        var Previous = CultureInfo.CurrentCulture;

        var Value = new UInt256(1234567);

        try
        {
            CultureInfo.CurrentCulture = Odd;

            // Assert: no provider means invariant.
            Assert.Equal("1,234,567", Value.ToString("N0", null));

            Assert.Equal("1234567", Value.ToString("D", null));

            Assert.Equal("1,234,567", $"{Value:N0}");

            Assert.Equal(Value, UInt256.Parse("+1234567", null));

            Assert.Equal(Value, UInt256.Parse("1,234,567", NumberStyles.Number, null));

            Assert.True(UInt256.TryParse("+1234567", null, out var Parsed));

            Assert.Equal(Value, Parsed);

            Assert.False(UInt256.TryParse("p1234567", null, out _));

            // Assert: an explicit provider is honoured.
            Assert.Equal("1_234_567", Value.ToString("N0", Odd));

            Assert.Equal(Value, UInt256.Parse("p1234567", Odd));

            Assert.Equal(Value, UInt256.Parse("1_234_567", NumberStyles.Number, Odd));
        }
        finally
        {
            CultureInfo.CurrentCulture = Previous;
        }
    }

    [Fact(DisplayName = "Every Explicit Cast To A Built-In Type Gives What BigInteger Gives, Or Throws As It Does, In Either Context.")]
    public void NarrowingCasts()
    {
        // Arrange
        var Random = new Random(5101);

        List<BigInteger> Numbers = [];

        foreach (var Hex in EdgeValues)
            Numbers.Add(Number(Hex));

        foreach (var Boundary in (BigInteger[])[sbyte.MaxValue, byte.MaxValue, short.MaxValue, ushort.MaxValue, int.MaxValue, uint.MaxValue, long.MaxValue, ulong.MaxValue, Int128.MaxValue, UInt128.MaxValue, (BigInteger)decimal.MaxValue])
            Numbers.AddRange([Boundary - 1, Boundary, Boundary + 1]);

        for (var Iteration = 0; Iteration < 5000; Iteration++)
        {
            var Bytes = new byte[Random.Next(1, 33)];

            Random.NextBytes(Bytes);

            Numbers.Add(new BigInteger(Bytes, isUnsigned: true, isBigEndian: true));
        }

        foreach (var Wide in Numbers)
        {
            var Value = Word(Wide);

            // Assert: BigInteger's explicit conversions always check the value; so must these.
            AssertCast(Wide, () => (sbyte)Wide, () => unchecked((sbyte)Value), () => checked((sbyte)Value));

            AssertCast(Wide, () => (byte)Wide, () => unchecked((byte)Value), () => checked((byte)Value));

            AssertCast(Wide, () => (short)Wide, () => unchecked((short)Value), () => checked((short)Value));

            AssertCast(Wide, () => (ushort)Wide, () => unchecked((ushort)Value), () => checked((ushort)Value));

            AssertCast(Wide, () => (int)Wide, () => unchecked((int)Value), () => checked((int)Value));

            AssertCast(Wide, () => (uint)Wide, () => unchecked((uint)Value), () => checked((uint)Value));

            AssertCast(Wide, () => (long)Wide, () => unchecked((long)Value), () => checked((long)Value));

            AssertCast(Wide, () => (ulong)Wide, () => unchecked((ulong)Value), () => checked((ulong)Value));

            AssertCast(Wide, () => (Int128)Wide, () => unchecked((Int128)Value), () => checked((Int128)Value));

            AssertCast(Wide, () => (UInt128)Wide, () => unchecked((UInt128)Value), () => checked((UInt128)Value));

            AssertCast(Wide, () => (decimal)Wide, () => unchecked((decimal)Value), () => checked((decimal)Value));

            AssertCast(Wide, () => (double)Wide, () => unchecked((double)Value), () => checked((double)Value));

            AssertCast(Wide, () => (float)Wide, () => unchecked((float)Value), () => checked((float)Value));

            AssertCast(Wide, () => (nint)Wide, () => unchecked((nint)Value), () => checked((nint)Value));

            AssertCast(Wide, () => (nuint)Wide, () => unchecked((nuint)Value), () => checked((nuint)Value));

            AssertCast(Wide, () => (char)Wide, () => unchecked((char)Value), () => checked((char)Value));
        }
    }

    /// <summary>
    /// The cast must give the same value as BigInteger's, or throw OverflowException where
    /// BigInteger's does, and it must do so in a checked and in an unchecked context alike.
    /// </summary>
    private static void AssertCast<TTarget>(BigInteger Wide, Func<TTarget> Oracle, Func<TTarget> Unchecked, Func<TTarget> Checked)
        where TTarget : IEquatable<TTarget>
    {
        TTarget Expected;

        try
        {
            Expected = Oracle();
        }
        catch (OverflowException)
        {
            foreach (var Cast in (Func<TTarget>[])[Unchecked, Checked])
            {
                try
                {
                    var Result = Cast();

                    Assert.Fail($"({typeof(TTarget).Name}){Wide} gave {Result} and did not throw.");
                }
                catch (OverflowException)
                {
                }
            }

            return;
        }

        if (Unchecked().Equals(Expected) is false || Checked().Equals(Expected) is false)
            Assert.Fail($"({typeof(TTarget).Name}){Wide} did not give {Expected}.");
    }

    [Fact(DisplayName = "A Cast In From Double, Float Or Decimal Truncates Toward Zero As BigInteger Does, And Throws For NaN, Infinity Or A Value Out Of Range.")]
    public void FloatingCastsIn()
    {
        // Arrange
        var Random = new Random(5201);

        List<double> Doubles =
        [
            0.0, -0.0, 0.5, -0.5, 1.9, -1.9, 1e30, -1e30, 9223372036854775808.0, 18446744073709551616.0, -9223372036854777856.0,
            Math.Pow(2, 255), -Math.Pow(2, 255), Math.BitDecrement(Math.Pow(2, 255)), Math.BitDecrement(-Math.Pow(2, 255)),
            Math.Pow(2, 256), Math.BitDecrement(Math.Pow(2, 256)), -Math.Pow(2, 256),
            double.MaxValue, double.MinValue, double.Epsilon, double.NaN, double.PositiveInfinity, double.NegativeInfinity,
        ];

        for (var Iteration = 0; Iteration < 5000; Iteration++)
            Doubles.Add((Random.NextDouble() - 0.5) * Math.Pow(2, Random.Next(-10, 262)));

        decimal[] Decimals = [0m, 0.5m, -0.5m, 1.9m, -1.9m, 123456789.987654321m, -123456789.987654321m, decimal.MaxValue, decimal.MinValue, decimal.One, decimal.MinusOne];

        // Assert
        foreach (var Source in Doubles)
        {
            AssertCastIn($"double {Source:R}", () => (BigInteger)Source, () => unchecked((UInt256)Source).ToBigInteger(), () => checked((UInt256)Source).ToBigInteger());

            var Single = (float)Source;

            AssertCastIn($"float {Single:R}", () => (BigInteger)Single, () => unchecked((UInt256)Single).ToBigInteger(), () => checked((UInt256)Single).ToBigInteger());
        }

        foreach (var Source in Decimals)
            AssertCastIn($"decimal {Source}", () => (BigInteger)Source, () => unchecked((UInt256)Source).ToBigInteger(), () => checked((UInt256)Source).ToBigInteger());
    }

    /// <summary>
    /// The cast in must give what the same cast into BigInteger gives when that is in range,
    /// and throw OverflowException where BigInteger's cast throws or its result is out of
    /// range, in a checked and in an unchecked context alike.
    /// </summary>
    private static void AssertCastIn(string What, Func<BigInteger> Oracle, Func<BigInteger> Unchecked, Func<BigInteger> Checked)
    {
        BigInteger? Expected;

        try
        {
            var Wide = Oracle();

            Expected = Wide >= BigInteger.Zero && Wide <= (Modulus - 1)
                ? Wide
                : null;
        }
        catch (OverflowException)
        {
            Expected = null;
        }

        foreach (var Cast in (Func<BigInteger>[])[Unchecked, Checked])
        {
            try
            {
                var Result = Cast();

                if (Expected is null || Result != Expected)
                    Assert.Fail($"The cast in of {What} gave {Result}, expected {(Expected is null ? "OverflowException" : $"{Expected}")}.");
            }
            catch (OverflowException)
            {
                if (Expected is not null)
                    Assert.Fail($"The cast in of {What} threw, expected {Expected}.");
            }
        }
    }
}
