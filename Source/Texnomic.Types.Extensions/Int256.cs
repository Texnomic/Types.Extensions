namespace Texnomic.Types.Extensions;

/// <summary>
/// A signed 256-bit two's complement integer: the Ethereum Virtual Machine word as the signed
/// opcodes and the ABI <c>int256</c> type read it.
/// </summary>
/// <remarks>
/// <para>
/// The value is held as one <see cref="UInt256"/>, so the struct has the same four
/// <see cref="ulong"/> limbs, is 32 bytes, immutable, and no arithmetic member allocates on the
/// heap. Every limb operation is the one <see cref="UInt256"/> already has; this type adds only
/// the signed reading of the same bits.
/// </para>
/// <para>
/// The type implements the <see cref="System.Numerics"/> generic math interfaces
/// (<see cref="IBinaryInteger{TSelf}"/>, <see cref="ISignedNumber{TSelf}"/>,
/// <see cref="IMinMaxValue{TSelf}"/>). Its operators keep the meaning they have on
/// <see cref="long"/> and <see cref="Int128"/>: <c>+</c>, <c>-</c> and <c>*</c> wrap and throw
/// <see cref="OverflowException"/> in a <c>checked</c> context, <c>/</c> and <c>%</c> truncate
/// toward zero, throw <see cref="DivideByZeroException"/> on a zero divisor and
/// <see cref="OverflowException"/> for <see cref="MinValue"/> divided by -1, comparisons are
/// signed, <c>&gt;&gt;</c> is arithmetic, <c>&gt;&gt;&gt;</c> is logical, and shift counts are
/// masked to the range 0 to 255.
/// </para>
/// <para>
/// Where the EVM differs from the operators, the behaviour is a named method.
/// <see cref="Add"/>, <see cref="Subtract"/>, <see cref="Multiply"/> and <see cref="Negate"/>
/// wrap in every context and never throw. <see cref="Divide"/> and <see cref="Mod"/> are
/// <c>SDIV</c> and <c>SMOD</c> and never throw: a zero divisor gives zero, and
/// <see cref="MinValue"/> divided by -1 gives <see cref="MinValue"/>. (<see cref="Abs"/> is not
/// an EVM operation and does throw, for <see cref="MinValue"/>.)
/// </para>
/// <para>
/// Everything else the EVM defines on a word is on <see cref="UInt256"/>, including the shifts
/// whose count saturates; <see cref="AsUnsigned"/> and <see cref="UInt256.AsSigned"/> move
/// between the two readings of the same bits at no cost:
/// <c>UInt256.ShiftRightArithmetic(Count, Value.AsUnsigned()).AsSigned()</c> is <c>SAR</c>.
/// There are no named shifts on this type, because an <see cref="int"/> converts implicitly
/// to it, so a method taking a count and a value would accept them in either order.
/// </para>
/// <para>
/// Explicit conversions out of the type check the value in every context and throw
/// <see cref="OverflowException"/> when it does not fit, as those of <see cref="BigInteger"/>
/// do; none truncates. Text is formatted and parsed with the invariant culture unless a
/// provider is given.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct Int256
    : IBinaryInteger<Int256>,
      ISignedNumber<Int256>,
      IMinMaxValue<Int256>
{
    /// <summary>The number of bytes in the encoding of a value: 32.</summary>
    public const int Size = UInt256.Size;

    private const int BitCount = 256;

    private static readonly BigInteger MinNumber = -(BigInteger.One << (BitCount - 1));

    private static readonly BigInteger MaxNumber = (BigInteger.One << (BitCount - 1)) - BigInteger.One;

    private readonly UInt256 Bits;

    /// <summary>Reads the bits of an unsigned word as two's complement.</summary>
    internal Int256(UInt256 Bits)
    {
        this.Bits = Bits;
    }

    /// <summary>
    /// Creates a value from the four 64-bit limbs of its two's complement encoding, least
    /// significant first. Bit 63 of <paramref name="Limb3"/> is the sign.
    /// </summary>
    /// <param name="Limb0">Bits 0 to 63.</param>
    /// <param name="Limb1">Bits 64 to 127.</param>
    /// <param name="Limb2">Bits 128 to 191.</param>
    /// <param name="Limb3">Bits 192 to 255.</param>
    public Int256(ulong Limb0, ulong Limb1, ulong Limb2, ulong Limb3) : this(new UInt256(Limb0, Limb1, Limb2, Limb3))
    {
    }

    /// <summary>Creates a value from a signed 64-bit integer, extending its sign.</summary>
    /// <param name="Value">The value to widen.</param>
    public Int256(long Value) : this(Extend(unchecked((ulong)Value), SignFill(Value < 0)))
    {
    }

    /// <summary>Creates a value from a signed 128-bit integer, extending its sign.</summary>
    /// <param name="Value">The value to widen.</param>
    public Int256(Int128 Value) : this(Extend(unchecked((ulong)Value), unchecked((ulong)(Value >> 64)), SignFill(Value < 0)))
    {
    }

    /// <summary>
    /// Creates a value from big-endian two's complement bytes. Input shorter than 32 bytes is
    /// left-padded with zeros, not with the sign, so it is never negative: one byte
    /// <c>0xff</c> is 255, and only a full 32-byte input can be negative. An empty span is zero.
    /// </summary>
    /// <param name="Bytes">Up to 32 big-endian bytes.</param>
    /// <exception cref="ArgumentException"><paramref name="Bytes"/> is longer than 32 bytes.</exception>
    public Int256(ReadOnlySpan<byte> Bytes)
    {
        if (Bytes.Length > Size)
            throw new ArgumentException($"A {nameof(Int256)} Takes At Most {Size} Bytes, Got {Bytes.Length}.", nameof(Bytes));

        Bits = new UInt256(Bytes);
    }

    /// <summary>The value 0.</summary>
    public static Int256 Zero => default;

    /// <summary>The value 1.</summary>
    public static Int256 One => new(UInt256.One);

    /// <summary>The value -1: every bit set.</summary>
    public static Int256 NegativeOne => new(UInt256.MaxValue);

    /// <summary>The smallest value: -2^255, only the sign bit set.</summary>
    public static Int256 MinValue => new(0, 0, 0, 0x8000_0000_0000_0000);

    /// <summary>The largest value: 2^255 - 1, every bit but the sign bit set.</summary>
    public static Int256 MaxValue => new(ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 0x7FFF_FFFF_FFFF_FFFF);

    /// <summary>Whether the value is 0.</summary>
    public bool IsZero => Bits.IsZero;

    /// <summary>Whether the value is below zero: bit 255 is set.</summary>
    public bool IsNegative => Bits.IsSignBitSet;

    /// <summary>-1 for a negative value, 0 for zero, 1 for a positive value.</summary>
    public int Sign
        => IsNegative
            ? -1
            : IsZero
                ? 0
                : 1;

    /// <summary>
    /// The magnitude as an unsigned word. The magnitude of <see cref="MinValue"/> is 2^255,
    /// which an unsigned word holds although this type does not.
    /// </summary>
    private UInt256 Magnitude
        => IsNegative
            ? unchecked(-Bits)
            : Bits;

    // ───────────────────────────── Bytes ─────────────────────────────

    /// <summary>Writes the value as exactly 32 bytes of big-endian two's complement.</summary>
    /// <param name="Destination">The buffer to write to.</param>
    /// <param name="BytesWritten">32 on success, otherwise 0.</param>
    /// <returns><c>false</c> when <paramref name="Destination"/> is shorter than 32 bytes.</returns>
    public bool TryWriteBytes(Span<byte> Destination, out int BytesWritten)
        => Bits.TryWriteBytes(Destination, out BytesWritten);

    /// <summary>
    /// Returns the value as a new array of exactly 32 bytes of big-endian two's complement:
    /// -1 is 32 bytes of <c>0xff</c>.
    /// </summary>
    public byte[] ToBytes() => Bits.ToBytes();

    // ───────────────────────────── Conversions ─────────────────────────────

    /// <summary>Widens a signed 64-bit integer; an <see cref="int"/> widens to it first.</summary>
    /// <param name="Value">The value to widen.</param>
    public static implicit operator Int256(long Value) => new(Value);

    /// <summary>Widens a signed 128-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static implicit operator Int256(Int128 Value) => new(Value);

    /// <summary>Converts to a <see cref="BigInteger"/>. Never loses information.</summary>
    /// <param name="Value">The value to convert.</param>
    public static implicit operator BigInteger(Int256 Value) => Value.ToBigInteger();

    // The explicit conversions out of this type check the value in every context, checked or
    // not, as the conversions out of BigInteger do: a value that does not fit throws, and no
    // cast truncates. Each built-in numeric type has its own operator, so that no cast goes
    // through a wider one and then narrows silently. The same holds for the casts in from
    // float, double and decimal, which would otherwise go through long. ToInt32, ToInt64 and
    // ToInt128, and the generic CreateTruncating, are the ways to keep only the low bits.

    /// <summary>Converts to <see cref="sbyte"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="sbyte"/>, in any context.</exception>
    public static explicit operator sbyte(Int256 Value)
        => Value.TryToInt64(out var Narrow) && Narrow is >= sbyte.MinValue and <= sbyte.MaxValue
            ? (sbyte)Narrow
            : throw Overflow(nameof(SByte));

    /// <summary>Converts to <see cref="byte"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="byte"/>, in any context.</exception>
    public static explicit operator byte(Int256 Value)
        => Value.TryToUInt64(out var Narrow) && Narrow <= byte.MaxValue
            ? (byte)Narrow
            : throw Overflow(nameof(Byte));

    /// <summary>Converts to <see cref="short"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="short"/>, in any context.</exception>
    public static explicit operator short(Int256 Value)
        => Value.TryToInt64(out var Narrow) && Narrow is >= short.MinValue and <= short.MaxValue
            ? (short)Narrow
            : throw Overflow(nameof(Int16));

    /// <summary>Converts to <see cref="ushort"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="ushort"/>, in any context.</exception>
    public static explicit operator ushort(Int256 Value)
        => Value.TryToUInt64(out var Narrow) && Narrow <= ushort.MaxValue
            ? (ushort)Narrow
            : throw Overflow(nameof(UInt16));

    /// <summary>Converts to <see cref="int"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="int"/>, in any context.</exception>
    public static explicit operator int(Int256 Value)
        => Value.TryToInt64(out var Narrow) && Narrow is >= int.MinValue and <= int.MaxValue
            ? (int)Narrow
            : throw Overflow(nameof(Int32));

    /// <summary>Converts to <see cref="uint"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="uint"/>, in any context.</exception>
    public static explicit operator uint(Int256 Value)
        => Value.TryToUInt64(out var Narrow) && Narrow <= uint.MaxValue
            ? (uint)Narrow
            : throw Overflow(nameof(UInt32));

    /// <summary>Converts to <see cref="long"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="long"/>, in any context.</exception>
    public static explicit operator long(Int256 Value)
        => Value.TryToInt64(out var Narrow)
            ? Narrow
            : throw Overflow(nameof(Int64));

    /// <summary>Converts to <see cref="nint"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="nint"/> on this process, in any context.</exception>
    public static explicit operator nint(Int256 Value)
        => Value.TryToInt64(out var Narrow) && Narrow >= nint.MinValue && Narrow <= nint.MaxValue
            ? (nint)Narrow
            : throw Overflow(nameof(IntPtr));

    /// <summary>Converts to <see cref="nuint"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative or above the range of <see cref="nuint"/> on this process, in any context.</exception>
    public static explicit operator nuint(Int256 Value)
        => Value.TryToUInt64(out var Narrow) && Narrow <= nuint.MaxValue
            ? (nuint)Narrow
            : throw Overflow(nameof(UIntPtr));

    /// <summary>Converts to <see cref="ulong"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative or above the range of <see cref="ulong"/>, in any context.</exception>
    public static explicit operator ulong(Int256 Value)
        => Value.TryToUInt64(out var Narrow)
            ? Narrow
            : throw Overflow(nameof(UInt64));

    /// <summary>Converts to <see cref="Int128"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="Int128"/>, in any context.</exception>
    public static explicit operator Int128(Int256 Value)
        => new Int256(Value.ToInt128()) == Value
            ? Value.ToInt128()
            : throw Overflow(nameof(Int128));

    /// <summary>Converts to <see cref="UInt128"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative or above the range of <see cref="UInt128"/>, in any context.</exception>
    public static explicit operator UInt128(Int256 Value)
        => (Value.Bits >> 128).IsZero
            ? Value.Bits.ToUInt128()
            : throw Overflow(nameof(UInt128));

    /// <summary>
    /// Converts to <see cref="float"/> as the conversion from <see cref="BigInteger"/> does: the
    /// nearest representable value, which is infinity for a magnitude beyond the range of
    /// <see cref="float"/> (about 3.4e38). Never throws. Allocates.
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    public static explicit operator float(Int256 Value) => (float)Value.ToBigInteger();

    /// <summary>
    /// Converts to the nearest <see cref="double"/>, as the conversion from
    /// <see cref="BigInteger"/> does. Every value of this type is within the range of
    /// <see cref="double"/>, so the result is finite. Never throws. Allocates.
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    public static explicit operator double(Int256 Value) => (double)Value.ToBigInteger();

    /// <summary>Converts to <see cref="decimal"/> by value. Allocates.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="decimal"/>, in any context.</exception>
    public static explicit operator decimal(Int256 Value) => (decimal)Value.ToBigInteger();

    /// <summary>
    /// Converts an unsigned word by value. To read the same bits as signed instead, use
    /// <see cref="UInt256.AsSigned"/>.
    /// </summary>
    /// <param name="Value">The word to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is 2^255 or more, in any context.</exception>
    public static explicit operator Int256(UInt256 Value)
        => Value.IsSignBitSet
            ? throw Overflow(nameof(Int256))
            : new Int256(Value);

    /// <summary>
    /// Converts to an unsigned word by value. To read the same bits as unsigned instead, use
    /// <see cref="AsUnsigned"/>.
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative, in any context.</exception>
    public static explicit operator UInt256(Int256 Value)
        => Value.IsNegative
            ? throw Overflow(nameof(UInt256))
            : Value.Bits;

    // The casts in from float, double and decimal have their own operators, so that none goes
    // through long and loses the value silently.

    // Do not remove one of these three operators alone. Casts that must not compile, such as
    // (Int256)ULongValue and (Int256)NUIntValue, are rejected only because the
    // compiler finds the float and decimal operators both applicable and cannot choose
    // (CS0457). With the decimal operator gone they would compile through float, and with the
    // float and double operators gone the casts from a floating value would again go through
    // long and lose the value silently. See docs/decisions/0003-int256.md.

    /// <summary>
    /// Converts a <see cref="float"/> by value, as the conversion to <see cref="BigInteger"/>
    /// does: the fraction is dropped (truncation toward zero).
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is not a number, is infinite, or is outside the range -2^255 to 2^255 - 1 once truncated, in any context.</exception>
    public static explicit operator Int256(float Value) => FromBigInteger((BigInteger)Value);

    /// <summary>
    /// Converts a <see cref="double"/> by value, as the conversion to <see cref="BigInteger"/>
    /// does: the fraction is dropped (truncation toward zero).
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is not a number, is infinite, or is outside the range -2^255 to 2^255 - 1 once truncated, in any context.</exception>
    public static explicit operator Int256(double Value) => FromBigInteger((BigInteger)Value);

    /// <summary>
    /// Converts a <see cref="decimal"/> by value, as the conversion to <see cref="BigInteger"/>
    /// does: the fraction is dropped (truncation toward zero).
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range -2^255 to 2^255 - 1 once truncated, in any context.</exception>
    public static explicit operator Int256(decimal Value) => FromBigInteger((BigInteger)Value);

    /// <summary>Converts a <see cref="BigInteger"/> in the range -2^255 to 2^255 - 1.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside that range, in any context.</exception>
    public static explicit operator Int256(BigInteger Value) => FromBigInteger(Value);

    /// <summary>Widens a signed 64-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static Int256 FromInt64(long Value) => new(Value);

    /// <summary>Widens a signed 128-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static Int256 FromInt128(Int128 Value) => new(Value);

    /// <summary>Converts a <see cref="BigInteger"/> in the range -2^255 to 2^255 - 1.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside that range.</exception>
    public static Int256 FromBigInteger(BigInteger Value)
    {
        if (Value < MinNumber || Value > MaxNumber)
            throw new OverflowException($"The Value Does Not Fit In A {nameof(Int256)}.");

        // Minimal two's complement is at most 32 bytes in this range; the bytes above it take the sign.
        Span<byte> Buffer = stackalloc byte[Size];

        Buffer.Fill(Value.Sign < 0 ? (byte)0xff : (byte)0x00);

        Span<byte> Minimal = stackalloc byte[Size];

        Value.TryWriteBytes(Minimal, out var Length, isUnsigned: false, isBigEndian: true);

        Minimal[..Length].CopyTo(Buffer[(Size - Length)..]);

        return new Int256(new UInt256(Buffer));
    }

    /// <summary>
    /// Returns the same 256 bits as an unsigned word, at no cost: -1 is 2^256 - 1. Use it to
    /// reach the word operations that live on <see cref="UInt256"/>.
    /// </summary>
    public UInt256 AsUnsigned() => Bits;

    /// <summary>
    /// Returns the low 32 bits as a signed integer, discarding the rest: this truncates and
    /// never throws, where the cast to <see cref="int"/> throws for a value that does not fit.
    /// </summary>
    public int ToInt32() => unchecked((int)Bits.ToUInt64());

    /// <summary>
    /// Returns the low 64 bits as a signed integer, discarding the rest: this truncates and
    /// never throws, where the cast to <see cref="long"/> throws for a value that does not fit.
    /// </summary>
    public long ToInt64() => unchecked((long)Bits.ToUInt64());

    /// <summary>
    /// Returns the low 128 bits as a signed integer, discarding the rest: this truncates and
    /// never throws, where the cast to <see cref="Int128"/> throws for a value that does not fit.
    /// </summary>
    public Int128 ToInt128() => unchecked((Int128)Bits.ToUInt128());

    /// <summary>Converts to a <see cref="BigInteger"/>. Never loses information.</summary>
    public BigInteger ToBigInteger() => Bits.ToSignedBigInteger();

    private bool TryToInt64(out long Result)
    {
        Result = ToInt64();

        return new Int256(Result) == this;
    }

    private bool TryToUInt64(out ulong Result)
    {
        Result = Bits.ToUInt64();

        return (Bits >> 64).IsZero;
    }

    private static OverflowException Overflow(string Target) => new($"The Value Does Not Fit In A {Target}.");

    private static ulong SignFill(bool Negative)
        => Negative
            ? ulong.MaxValue
            : 0;

    private static UInt256 Extend(ulong Limb0, ulong Fill) => new(Limb0, Fill, Fill, Fill);

    private static UInt256 Extend(ulong Limb0, ulong Limb1, ulong Fill) => new(Limb0, Limb1, Fill, Fill);
}
