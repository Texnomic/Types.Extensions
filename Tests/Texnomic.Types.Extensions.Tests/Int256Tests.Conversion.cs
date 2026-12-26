namespace Texnomic.Types.Extensions.Tests;

public sealed partial class Int256Tests
{
    private static readonly string AllOnes = new('f', 64);

    [Fact(DisplayName = "The Constants Are 0, 1, -1, -2^255 And 2^255 - 1.")]
    public void Constants()
    {
        Assert.Equal(BigInteger.Zero, Read(Int256.Zero));

        Assert.Equal(BigInteger.One, Read(Int256.One));

        Assert.Equal(BigInteger.MinusOne, Read(Int256.NegativeOne));

        Assert.Equal(Min, Read(Int256.MinValue));

        Assert.Equal(Max, Read(Int256.MaxValue));

        Assert.Equal(default, Int256.Zero);

        Assert.Equal(32, Int256.Size);

        Assert.Equal(32, Unsafe.SizeOf<Int256>());
    }

    [Theory(DisplayName = "Signed Built-In Integers Widen With Their Sign.")]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(-1L)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void WidenSigned(long Number)
    {
        // Act
        Int256 Implicit = Number;

        Int256 FromWide = (Int128)Number;

        // Assert
        Assert.Equal(Number, Read(Implicit));

        Assert.Equal(Number, Read(new Int256(Number)));

        Assert.Equal(Number, Read(Int256.FromInt64(Number)));

        Assert.Equal(Number, Read(FromWide));

        Assert.Equal(Number, Read(Int256.FromInt128(Number)));
    }

    [Fact(DisplayName = "Int128 Widens With Its Sign At Both Ends Of Its Range.")]
    public void WidenInt128()
    {
        // Act
        Int256 Smallest = Int128.MinValue;

        Int256 Largest = Int128.MaxValue;

        // Assert
        Assert.Equal(-(BigInteger.One << 127), Read(Smallest));

        Assert.Equal((BigInteger.One << 127) - 1, Read(Largest));

        Assert.Equal(-(BigInteger.One << 127), Read(new Int256(Int128.MinValue)));
    }

    [Fact(DisplayName = "Every Explicit Cast To A Built-In Type Gives What BigInteger Gives, Or Throws As It Does, In Either Context.")]
    public void NarrowingCasts()
    {
        // Arrange
        var Random = new Random(3101);

        List<BigInteger> Numbers = [.. Edges];

        foreach (var Boundary in (BigInteger[])[sbyte.MinValue, sbyte.MaxValue, byte.MaxValue, short.MinValue, short.MaxValue, ushort.MaxValue, int.MinValue, int.MaxValue, uint.MaxValue, long.MinValue, long.MaxValue, ulong.MaxValue, Int128.MinValue, Int128.MaxValue, UInt128.MaxValue, (BigInteger)decimal.MaxValue, (BigInteger)decimal.MinValue])
            Numbers.AddRange([Boundary - 1, Boundary, Boundary + 1]);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            Numbers.Add(NextOperand(Random));

        foreach (var Number in Numbers)
        {
            var Value = Make(Number);

            // Assert: BigInteger's explicit conversions always check the value; so must these.
            AssertCast(Number, () => (sbyte)Number, () => unchecked((sbyte)Value), () => checked((sbyte)Value));

            AssertCast(Number, () => (byte)Number, () => unchecked((byte)Value), () => checked((byte)Value));

            AssertCast(Number, () => (short)Number, () => unchecked((short)Value), () => checked((short)Value));

            AssertCast(Number, () => (ushort)Number, () => unchecked((ushort)Value), () => checked((ushort)Value));

            AssertCast(Number, () => (int)Number, () => unchecked((int)Value), () => checked((int)Value));

            AssertCast(Number, () => (uint)Number, () => unchecked((uint)Value), () => checked((uint)Value));

            AssertCast(Number, () => (long)Number, () => unchecked((long)Value), () => checked((long)Value));

            AssertCast(Number, () => (ulong)Number, () => unchecked((ulong)Value), () => checked((ulong)Value));

            AssertCast(Number, () => (Int128)Number, () => unchecked((Int128)Value), () => checked((Int128)Value));

            AssertCast(Number, () => (UInt128)Number, () => unchecked((UInt128)Value), () => checked((UInt128)Value));

            AssertCast(Number, () => (decimal)Number, () => unchecked((decimal)Value), () => checked((decimal)Value));

            AssertCast(Number, () => (double)Number, () => unchecked((double)Value), () => checked((double)Value));

            AssertCast(Number, () => (float)Number, () => unchecked((float)Value), () => checked((float)Value));

            AssertCast(Number, () => (nint)Number, () => unchecked((nint)Value), () => checked((nint)Value));

            AssertCast(Number, () => (nuint)Number, () => unchecked((nuint)Value), () => checked((nuint)Value));

            AssertCast(Number, () => (char)Number, () => unchecked((char)Value), () => checked((char)Value));
        }
    }

    [Fact(DisplayName = "ToInt32, ToInt64 And ToInt128 Keep The Low Bits And Never Throw.")]
    public void TruncatingMembers()
    {
        // Arrange
        var Random = new Random(3102);

        List<BigInteger> Numbers = [.. Edges];

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            Numbers.Add(NextOperand(Random));

        foreach (var Number in Numbers)
        {
            var Value = Make(Number);

            var Unsigned = Number.Sign < 0
                ? Number + Modulus
                : Number;

            // Act
            var Low32 = unchecked((int)(uint)(Unsigned & uint.MaxValue));

            var Low64 = unchecked((long)(ulong)(Unsigned & ulong.MaxValue));

            var Low128 = unchecked((Int128)(UInt128)(Unsigned & (BigInteger)UInt128.MaxValue));

            // Assert
            if (Value.ToInt32() != Low32 || Value.ToInt64() != Low64 || Value.ToInt128() != Low128)
                Assert.Fail($"The truncating members did not keep the low bits of {Number}.");

            if (int.CreateTruncating(Value) != Low32 || long.CreateTruncating(Value) != Low64)
                Assert.Fail($"CreateTruncating did not keep the low bits of {Number}.");
        }
    }

    [Fact(DisplayName = "A Cast Between The Signed And Unsigned Word Checks The Value In Either Context; AsSigned And AsUnsigned Keep The Bits.")]
    public void SignedUnsignedCasts()
    {
        foreach (var Number in Edges)
        {
            // Arrange
            var Value = Make(Number);

            var Unsigned = Number.Sign < 0
                ? Number + Modulus
                : Number;

            var Word = UInt256.FromBigInteger(Unsigned);

            // Assert: the same bits through the named members, in any context.
            Assert.Equal(Word, Value.AsUnsigned());

            Assert.Equal(Value, Word.AsSigned());

            Assert.Equal(Value.ToBytes(), Word.ToBytes());

            // Assert: by value through the casts, in any context.
            if (Number.Sign < 0)
            {
                Assert.Throws<OverflowException>(() => unchecked((UInt256)Value));

                Assert.Throws<OverflowException>(() => checked((UInt256)Value));

                Assert.Throws<OverflowException>(() => unchecked((Int256)Word));

                Assert.Throws<OverflowException>(() => checked((Int256)Word));
            }
            else
            {
                Assert.Equal(Word, unchecked((UInt256)Value));

                Assert.Equal(Word, checked((UInt256)Value));

                Assert.Equal(Value, unchecked((Int256)Word));

                Assert.Equal(Value, checked((Int256)Word));
            }
        }
    }

    [Fact(DisplayName = "BigInteger Converts Both Ways And Out-Of-Range Values Throw In Any Context.")]
    public void BigIntegerConversions()
    {
        foreach (var Number in Edges)
        {
            // Act
            BigInteger Implicit = Make(Number);

            // Assert
            Assert.Equal(Number, Implicit);

            Assert.Equal(Number, Make(Number).ToBigInteger());

            Assert.Equal(Make(Number), (Int256)Number);

            Assert.Equal(Make(Number), Int256.FromBigInteger(Number));
        }

        Assert.Throws<OverflowException>(() => unchecked((Int256)(Max + 1)));

        Assert.Throws<OverflowException>(() => unchecked((Int256)(Min - 1)));

        Assert.Throws<OverflowException>(() => Int256.FromBigInteger(Modulus - 1));

        Assert.Throws<OverflowException>(() => Int256.FromBigInteger(-Modulus));
    }

    [Fact(DisplayName = "FromBigInteger Round-Trips Random Values Of Every Length.")]
    public void BigIntegerRandomRoundTrip()
    {
        // Arrange
        var Random = new Random(3201);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var Number = NextOperand(Random);

            // Assert
            AssertEqual(Number, Int256.FromBigInteger(Number), $"FromBigInteger({Number})");

            if (Make(Number).ToBigInteger() != Number)
                Assert.Fail($"ToBigInteger of {Number} did not round-trip.");
        }
    }

    [Theory(DisplayName = "The Byte Constructor Reads A Big-Endian Word And Zero-Extends Shorter Input.")]
    [InlineData("", "0")]
    [InlineData("00", "0")]
    [InlineData("01", "1")]
    [InlineData("ff", "255")]
    [InlineData("80", "128")]
    [InlineData("ffff", "65535")]
    [InlineData("00000000000000000000000000000000000000000000000000000000000000ff", "255")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff80", "-128")]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "452312848583266388373324160190187140051835877600158453279131187530910662655")]
    public void ByteConstructor(string Hex, string Expected)
    {
        // Arrange
        var Bytes = Convert.FromHexString(Hex);

        // Act
        var Value = new Int256(Bytes);

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value.ToBigInteger());
    }

    [Fact(DisplayName = "The Byte Constructor Rejects More Than 32 Bytes.")]
    public void ByteConstructorTooLong()
    {
        Assert.Throws<ArgumentException>(() => new Int256(new byte[33]));
    }

    [Fact(DisplayName = "ToBytes And The Writers Emit 32 Bytes Of Two's Complement In Both Byte Orders.")]
    public void ByteWriters()
    {
        foreach (var Number in Edges)
        {
            // Arrange
            var Value = Make(Number);

            var Expected = new byte[32];

            Array.Fill(Expected, Number.Sign < 0 ? (byte)0xff : (byte)0x00);

            var Minimal = Number.ToByteArray(isUnsigned: false, isBigEndian: true);

            Minimal.CopyTo(Expected, 32 - Minimal.Length);

            var Big = new byte[34];

            var Little = new byte[34];

            // Act
            var WroteBytes = Value.TryWriteBytes(Big, out var BytesWritten);

            var WroteBig = Value.TryWriteBigEndian(Big, out var BigWritten);

            var WroteLittle = Value.TryWriteLittleEndian(Little, out var LittleWritten);

            // Assert
            Assert.Equal(Expected, Value.ToBytes());

            Assert.True(WroteBytes && WroteBig && WroteLittle);

            Assert.Equal([32, 32, 32], (int[])[BytesWritten, BigWritten, LittleWritten]);

            Assert.Equal(Expected, Big[..32]);

            Assert.Equal(Expected.Reverse(), Little[..32]);

            Assert.Equal(Value, new Int256(Value.ToBytes()));

            Assert.Equal(32, Value.GetByteCount());
        }
    }

    [Fact(DisplayName = "The Writers Refuse A Buffer Shorter Than 32 Bytes.")]
    public void ByteWritersShortBuffer()
    {
        // Arrange
        var Short = new byte[31];

        // Assert
        Assert.False(Int256.NegativeOne.TryWriteBytes(Short, out var First));

        Assert.False(Int256.NegativeOne.TryWriteBigEndian(Short, out var Second));

        Assert.False(Int256.NegativeOne.TryWriteLittleEndian(Short, out var Third));

        Assert.Equal(0, First + Second + Third);

        Assert.Equal(new byte[31], Short);
    }

    [Theory(DisplayName = "TryReadBigEndian And TryReadLittleEndian Read An Integer At Its Own Length And Reject What Does Not Fit.")]
    [InlineData("", false, "0")]
    [InlineData("ff", false, "-1")]
    [InlineData("ff", true, "255")]
    [InlineData("80", false, "-128")]
    [InlineData("7f", false, "127")]
    [InlineData("00ff", false, "255")]
    [InlineData("ff8000000000000000000000000000000000000000000000000000000000000000", false, "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("007fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", true, "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("008000000000000000000000000000000000000000000000000000000000000000", true, null)]
    [InlineData("008000000000000000000000000000000000000000000000000000000000000000", false, null)]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", true, null)]
    [InlineData("ff7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", false, null)]
    [InlineData("01000000000000000000000000000000000000000000000000000000000000000000", true, null)]
    public void TryReadVectors(string Hex, bool IsUnsigned, string Expected)
    {
        // Arrange
        var BigEndian = Convert.FromHexString(Hex);

        var LittleEndian = BigEndian.Reverse().ToArray();

        // Act
        var ReadBig = Int256.TryReadBigEndian(BigEndian, IsUnsigned, out var FromBig);

        var ReadLittle = Int256.TryReadLittleEndian(LittleEndian, IsUnsigned, out var FromLittle);

        // Assert
        Assert.Equal(Expected is not null, ReadBig);

        Assert.Equal(Expected is not null, ReadLittle);

        var Number = Expected is null
            ? BigInteger.Zero
            : BigInteger.Parse(Expected, CultureInfo.InvariantCulture);

        Assert.Equal(Number, FromBig.ToBigInteger());

        Assert.Equal(Number, FromLittle.ToBigInteger());
    }

    [Fact(DisplayName = "TryReadBigEndian And TryReadLittleEndian Agree With BigInteger On Random Input Up To 40 Bytes.")]
    public void TryReadRandom()
    {
        // Arrange
        var Random = new Random(3301);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var Source = new byte[Random.Next(0, 41)];

            Random.NextBytes(Source);

            // Half the long inputs get a plain sign extension, so that some of them fit.
            if (Source.Length > 32 && Random.Next(2) is 0)
                Array.Fill(Source, Random.Next(2) is 0 ? (byte)0x00 : (byte)0xff, 0, Source.Length - 32);

            var IsUnsigned = Random.Next(2) is 0;

            var Number = new BigInteger(Source, IsUnsigned, isBigEndian: true);

            var Reversed = Source.Reverse().ToArray();

            // Act
            var ReadBig = Int256.TryReadBigEndian(Source, IsUnsigned, out var FromBig);

            var ReadLittle = Int256.TryReadLittleEndian(Reversed, IsUnsigned, out var FromLittle);

            // Assert
            var Expected = Fits(Number)
                ? Number
                : BigInteger.Zero;

            if (ReadBig != Fits(Number) || ReadLittle != Fits(Number) || Read(FromBig) != Expected || Read(FromLittle) != Expected)
                Assert.Fail($"TryRead of {Convert.ToHexString(Source)} (unsigned: {IsUnsigned}) disagrees with BigInteger {Number}.");
        }
    }

    [Fact(DisplayName = "ToString Is The 0x Word And Parses Back; The D Format Is Invariant Decimal With A Leading Minus.")]
    public void DecimalText()
    {
        // Arrange
        var Random = new Random(3401);

        List<BigInteger> Numbers = [.. Edges];

        for (var Iteration = 0; Iteration < 1000; Iteration++)
            Numbers.Add(NextOperand(Random));

        foreach (var Number in Numbers)
        {
            var Value = Make(Number);

            var Expected = Number.ToString(CultureInfo.InvariantCulture);

            // Act
            var Text = Value.ToString();

            var Parsed = Int256.Parse(Text, CultureInfo.InvariantCulture);

            var TryParsed = Int256.TryParse(Text.AsSpan(), CultureInfo.InvariantCulture, out var Tried);

            var Word = Number.AsInt256Hex();

            // Assert: the default text is the word, on every path that takes no format.
            if (Text != Word || Parsed != Value || TryParsed is false || Tried != Value)
                Assert.Fail($"{Number} printed as {Text} and did not round-trip.");

            if (Value.ToString(null, CultureInfo.InvariantCulture) != Word || Value.ToString(string.Empty, null) != Word || $"{Value}" != Word)
                Assert.Fail($"{Number} did not format as the word through the format overloads.");

            // Assert: decimal is still there by name, and parses back.
            var Decimal = Value.ToString("D", CultureInfo.InvariantCulture);

            if (Decimal != Expected || Int256.Parse(Decimal, CultureInfo.InvariantCulture) != Value)
                Assert.Fail($"{Number} did not format as decimal with the D format.");
        }
    }

    [Theory(DisplayName = "Parse Reads A 0x Word As Two's Complement, Zero-Extending A Short One.")]
    [InlineData("0x0", "0")]
    [InlineData("0xff", "255")]
    [InlineData("0XFF", "255")]
    [InlineData(" 0xff", "255")]
    [InlineData("0x00000000000000000000000000000000000000000000000000000000000000ff", "255")]
    [InlineData("0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1")]
    [InlineData("0xFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF80", "-128")]
    [InlineData("0x8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("0x7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("0xfffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "7237005577332262213973186563042994240829374041602535252466099000494570602495")]
    public void HexText(string Text, string Expected)
    {
        // Arrange
        var Number = BigInteger.Parse(Expected, CultureInfo.InvariantCulture);

        // Act
        var Parsed = Int256.Parse(Text, CultureInfo.InvariantCulture);

        var TryParsed = Int256.TryParse(Text, CultureInfo.InvariantCulture, out var Tried);

        // Assert
        Assert.Equal(Number, Parsed.ToBigInteger());

        Assert.True(TryParsed);

        Assert.Equal(Parsed, Tried);
    }

    [Theory(DisplayName = "Parse Rejects Malformed Text With FormatException And Out-Of-Range Text With OverflowException.")]
    [InlineData("", false)]
    [InlineData("abc", false)]
    [InlineData("0x", false)]
    [InlineData("-0x1", false)]
    [InlineData("0x-1", false)]
    [InlineData("0xzz", false)]
    [InlineData("1.5", false)]
    [InlineData("--1", false)]
    [InlineData("57896044618658097711785492504343953926634992332820282019728792003956564819968", true)]
    [InlineData("-57896044618658097711785492504343953926634992332820282019728792003956564819969", true)]
    [InlineData("0x10000000000000000000000000000000000000000000000000000000000000000", true)]
    public void BadText(string Text, bool Overflows)
    {
        // Act
        var Error = Record.Exception(() => Int256.Parse(Text, CultureInfo.InvariantCulture));

        var TryParsed = Int256.TryParse(Text, CultureInfo.InvariantCulture, out var Tried);

        // Assert
        Assert.IsType(Overflows ? typeof(OverflowException) : typeof(FormatException), Error);

        Assert.False(TryParsed);

        Assert.Equal(Int256.Zero, Tried);
    }

    [Fact(DisplayName = "Parse And TryParse Handle Null As The Framework Does.")]
    public void NullText()
    {
        Assert.Throws<ArgumentNullException>(() => Int256.Parse(null, CultureInfo.InvariantCulture));

        Assert.Throws<ArgumentNullException>(() => Int256.Parse(null, NumberStyles.Integer, CultureInfo.InvariantCulture));

        Assert.False(Int256.TryParse(null, CultureInfo.InvariantCulture, out _));

        Assert.False(Int256.TryParse(null, NumberStyles.Integer, CultureInfo.InvariantCulture, out _));
    }

    [Fact(DisplayName = "AsHex And The Hex Formats Show The Two's Complement Word.")]
    public void HexFormats()
    {
        // Arrange
        Int256 MinusOne = -1;

        Int256 TwoFiveFive = 255;

        // Assert
        Assert.Equal($"0x{AllOnes}", MinusOne.AsHex());

        Assert.Equal(AllOnes, MinusOne.AsHex(Prefixed: false));

        Assert.Equal($"0x{new string('0', 62)}ff", TwoFiveFive.AsHex());

        Assert.Equal(AllOnes, MinusOne.ToString("x", CultureInfo.InvariantCulture));

        Assert.Equal(AllOnes.ToUpperInvariant(), MinusOne.ToString("X", CultureInfo.InvariantCulture));

        Assert.Equal("ff", TwoFiveFive.ToString("x", CultureInfo.InvariantCulture));

        Assert.Equal("00ff", TwoFiveFive.ToString("x4", CultureInfo.InvariantCulture));

        Assert.Equal(new string('1', 256), MinusOne.ToString("b", CultureInfo.InvariantCulture));

        Assert.Equal("-1,000", ((Int256)(-1000)).ToString("N0", CultureInfo.InvariantCulture));

        // Assert: the same digits as Int128 gives for the same small values, at its own width.
        Assert.Equal(new string('f', 32), Int128.NegativeOne.ToString("x", CultureInfo.InvariantCulture));

        foreach (var Number in Edges)
        {
            Assert.Equal(Number.AsInt256Hex(), Make(Number).AsHex());

            Assert.Equal(Make(Number), Int256.Parse(Make(Number).AsHex(), CultureInfo.InvariantCulture));

            Assert.Equal(Make(Number), Int256.Parse(Make(Number).AsHex(Prefixed: false), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }
    }

    [Fact(DisplayName = "TryFormat Writes The Text Or Reports A Short Buffer.")]
    public void TryFormat()
    {
        // Arrange
        Int256 Value = -12345;

        Span<char> Roomy = stackalloc char[80];

        Span<char> Tight = stackalloc char[65];

        Span<char> Small = stackalloc char[8];

        // Act: the default text is 66 characters; the D format is as short as the number.
        var Wrote = Value.TryFormat(Roomy, out var CharsWritten, default, CultureInfo.InvariantCulture);

        var Refused = Value.TryFormat(Tight, out var NotWritten, default, CultureInfo.InvariantCulture);

        var WroteDecimal = Value.TryFormat(Small, out var DecimalWritten, "D", CultureInfo.InvariantCulture);

        // Assert
        Assert.True(Wrote);

        Assert.Equal(66, CharsWritten);

        Assert.Equal($"0x{new string('f', 60)}cfc7", Roomy[..CharsWritten].ToString());

        Assert.True(WroteDecimal);

        Assert.Equal("-12345", Small[..DecimalWritten].ToString());

        Assert.False(Refused);

        Assert.Equal(0, NotWritten);
    }

    [Fact(DisplayName = "Literals, Casts And Mixed Arithmetic Compile Without Ambiguity For Both Word Types.")]
    public void LiteralsAndCasts()
    {
        // Arrange: every line here is a compile probe as much as a test.
        var Count = 3;

        var Wide = 4L;

        byte Small = 5;

        uint Medium = 6;

        Int256 Signed = 5;

        UInt256 Unsigned = 5;

        // Act
        Signed = -5;

        Signed = Count;

        Signed = Wide;

        Signed = Small;

        Signed = Medium;

        Signed = (Int128)7;

        Signed = (Int256)Count + 1;

        Signed = Signed + Count - Wide * Small / Medium % 7;

        Signed <<= 1;

        Signed >>= 1;

        Signed >>>= 1;

        Unsigned = 7;

        Unsigned = Small;

        Unsigned = Medium;

        Unsigned = (UInt256)Small + 1;

        Unsigned += 1;

        Unsigned = UInt256.ShiftLeft(Count, Unsigned);

        var Mixed = Signed + (Int256)Unsigned;

        var Back = Signed.AsUnsigned() + Unsigned;

        BigInteger Sum = Signed;

        Sum += Unsigned;

        // Assert
        Assert.True(Signed < 0 || Signed >= 0);

        Assert.True(Signed != 1 || Signed == 1);

        Assert.True(Unsigned > 0);

        Assert.Equal(Mixed.AsUnsigned(), Back);

        Assert.Equal((BigInteger)Signed + Unsigned, Sum);

        Assert.Equal(-1, (int)Int256.NegativeOne);

        Assert.Equal(-1L, (long)Int256.NegativeOne);

        Assert.Equal((short)-1, (short)Int256.NegativeOne);

        Assert.Equal(7u, (uint)(Int256)7);

        Assert.Equal(7.0, (double)(Int256)7);

        Assert.Equal(7m, (decimal)(Int256)7);

        Assert.Equal('A', (char)(Int256)65);

        Assert.Equal((nint)7, (nint)(Int256)7);
    }

    [Fact(DisplayName = "Without A Provider, Formatting And Parsing Use The Invariant Culture Whatever The Current Culture Is.")]
    public void InvariantWithoutProvider()
    {
        // Arrange: a culture whose negative sign is not the ASCII minus.
        var Tilde = (CultureInfo)CultureInfo.InvariantCulture.Clone();

        Tilde.NumberFormat.NegativeSign = "~";

        Tilde.NumberFormat.NumberGroupSeparator = "_";

        var Previous = CultureInfo.CurrentCulture;

        Int256 Value = -1234567;

        try
        {
            CultureInfo.CurrentCulture = Tilde;

            Span<char> Buffer = stackalloc char[80];

            var Word = $"0x{new string('f', 58)}ed2979";

            // Act
            var Formatted = Value.TryFormat(Buffer, out var CharsWritten, default, null);

            // Assert: no provider means invariant, on every path.
            Assert.Equal(Word, Value.ToString());

            Assert.Equal(Word, Value.ToString(null, null));

            Assert.Equal("-1234567", Value.ToString("D", null));

            Assert.Equal("-1,234,567", Value.ToString("N0", null));

            Assert.Equal(Word, $"{Value}");

            Assert.Equal("-1234567", $"{Value:D}");

            Assert.Equal(Word, string.Format(null, "{0}", Value));

            Assert.True(Formatted);

            Assert.Equal(Word, Buffer[..CharsWritten].ToString());

            Assert.Equal(Value, Int256.Parse("-1234567", null));

            Assert.Equal(Value, Int256.Parse("-1234567".AsSpan(), null));

            Assert.Equal(Value, Int256.Parse("-1234567", NumberStyles.Integer, null));

            Assert.True(Int256.TryParse("-1234567", null, out var Parsed));

            Assert.Equal(Value, Parsed);

            Assert.False(Int256.TryParse("~1234567", null, out _));

            Assert.Throws<FormatException>(() => Int256.Parse("~1234567", null));

            // Assert: an explicit provider is honoured.
            Assert.Equal(Word, Value.ToString(null, Tilde));

            Assert.Equal("~1234567", Value.ToString("D", Tilde));

            Assert.Equal("~1_234_567", Value.ToString("N0", Tilde));

            Assert.Equal("~1234567", string.Format(Tilde, "{0:D}", Value));

            Assert.Equal(Value, Int256.Parse("~1234567", Tilde));

            Assert.True(Int256.TryParse("~1234567", Tilde, out var WithProvider));

            Assert.Equal(Value, WithProvider);

            Assert.False(Int256.TryParse("-1234567", Tilde, out _));
        }
        finally
        {
            CultureInfo.CurrentCulture = Previous;
        }
    }

    /// <summary>
    /// The cast must give the same value as BigInteger's, or throw OverflowException where
    /// BigInteger's does, and it must do so in a checked and in an unchecked context alike.
    /// </summary>
    private static void AssertCast<TTarget>(BigInteger Number, Func<TTarget> Oracle, Func<TTarget> Unchecked, Func<TTarget> Checked)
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

                    Assert.Fail($"({typeof(TTarget).Name}){Number} gave {Result} and did not throw.");
                }
                catch (OverflowException)
                {
                }
            }

            return;
        }

        if (Unchecked().Equals(Expected) is false || Checked().Equals(Expected) is false)
            Assert.Fail($"({typeof(TTarget).Name}){Number} did not give {Expected}.");
    }

    [Fact(DisplayName = "A Cast In From Double, Float Or Decimal Truncates Toward Zero As BigInteger Does, And Throws For NaN, Infinity Or A Value Out Of Range.")]
    public void FloatingCastsIn()
    {
        // Arrange
        var Random = new Random(3501);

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
            AssertCastIn($"double {Source:R}", () => (BigInteger)Source, () => unchecked((Int256)Source).ToBigInteger(), () => checked((Int256)Source).ToBigInteger());

            var Single = (float)Source;

            AssertCastIn($"float {Single:R}", () => (BigInteger)Single, () => unchecked((Int256)Single).ToBigInteger(), () => checked((Int256)Single).ToBigInteger());
        }

        foreach (var Source in Decimals)
            AssertCastIn($"decimal {Source}", () => (BigInteger)Source, () => unchecked((Int256)Source).ToBigInteger(), () => checked((Int256)Source).ToBigInteger());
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

            Expected = Wide >= Min && Wide <= Max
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
