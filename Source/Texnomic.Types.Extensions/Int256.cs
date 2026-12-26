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
/// The named methods (<see cref="Add"/>, <see cref="Subtract"/>, <see cref="Multiply"/>,
/// <see cref="Negate"/>, <see cref="Divide"/>, <see cref="Mod"/>, <see cref="ShiftLeft"/>,
/// <see cref="ShiftRight"/>) follow the EVM and never throw: they wrap, a zero divisor gives
/// zero, <see cref="MinValue"/> divided by -1 gives <see cref="MinValue"/>, and a shift count
/// of 256 or more saturates. Everything else the EVM defines on a word is on
/// <see cref="UInt256"/>; <see cref="AsUnsigned"/> and <see cref="UInt256.AsSigned"/> move
/// between the two readings of the same bits at no cost.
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

    /// <summary>Returns the low 32 bits as a signed integer, discarding the rest.</summary>
    /// <param name="Value">The value to truncate.</param>
    public static explicit operator int(Int256 Value) => unchecked((int)(ulong)Value.Bits);

    /// <summary>Returns the low 64 bits as a signed integer, discarding the rest.</summary>
    /// <param name="Value">The value to truncate.</param>
    public static explicit operator long(Int256 Value) => unchecked((long)(ulong)Value.Bits);

    /// <summary>Returns the low 128 bits as a signed integer, discarding the rest.</summary>
    /// <param name="Value">The value to truncate.</param>
    public static explicit operator Int128(Int256 Value) => unchecked((Int128)(UInt128)Value.Bits);

    /// <summary>Narrows to 32 bits in a <c>checked</c> context.</summary>
    /// <param name="Value">The value to narrow.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="int"/>.</exception>
    public static explicit operator checked int(Int256 Value)
    {
        var Narrow = unchecked((int)Value);

        return new Int256(Narrow) == Value
            ? Narrow
            : throw new OverflowException($"The Value Does Not Fit In A {nameof(Int32)}.");
    }

    /// <summary>Narrows to 64 bits in a <c>checked</c> context.</summary>
    /// <param name="Value">The value to narrow.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="long"/>.</exception>
    public static explicit operator checked long(Int256 Value)
    {
        var Narrow = unchecked((long)Value);

        return new Int256(Narrow) == Value
            ? Narrow
            : throw new OverflowException($"The Value Does Not Fit In A {nameof(Int64)}.");
    }

    /// <summary>Narrows to 128 bits in a <c>checked</c> context.</summary>
    /// <param name="Value">The value to narrow.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range of <see cref="Int128"/>.</exception>
    public static explicit operator checked Int128(Int256 Value)
    {
        var Narrow = unchecked((Int128)Value);

        return new Int256(Narrow) == Value
            ? Narrow
            : throw new OverflowException($"The Value Does Not Fit In A {nameof(Int128)}.");
    }

    /// <summary>
    /// Reads the bits of an unsigned word as two's complement, as a cast from
    /// <see cref="ulong"/> to <see cref="long"/> does: a word of 2^255 or more comes out
    /// negative. The same as <see cref="UInt256.AsSigned"/>.
    /// </summary>
    /// <param name="Value">The word to reinterpret.</param>
    public static explicit operator Int256(UInt256 Value) => new(Value);

    /// <summary>Converts an unsigned word by value in a <c>checked</c> context.</summary>
    /// <param name="Value">The word to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is 2^255 or more.</exception>
    public static explicit operator checked Int256(UInt256 Value)
        => Value.IsSignBitSet
            ? throw new OverflowException($"The Value Does Not Fit In A {nameof(Int256)}.")
            : new Int256(Value);

    /// <summary>
    /// Returns the bits as an unsigned word, as a cast from <see cref="long"/> to
    /// <see cref="ulong"/> does: a negative value comes out as 2^256 plus the value. The same
    /// as <see cref="AsUnsigned"/>.
    /// </summary>
    /// <param name="Value">The value to reinterpret.</param>
    public static explicit operator UInt256(Int256 Value) => Value.Bits;

    /// <summary>Converts to an unsigned word by value in a <c>checked</c> context.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative.</exception>
    public static explicit operator checked UInt256(Int256 Value)
        => Value.IsNegative
            ? throw new OverflowException($"A Negative Value Does Not Fit In A {nameof(UInt256)}.")
            : Value.Bits;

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

    /// <summary>Returns the low 32 bits as a signed integer, discarding the rest.</summary>
    public int ToInt32() => unchecked((int)this);

    /// <summary>Returns the low 64 bits as a signed integer, discarding the rest.</summary>
    public long ToInt64() => unchecked((long)this);

    /// <summary>Returns the low 128 bits as a signed integer, discarding the rest.</summary>
    public Int128 ToInt128() => unchecked((Int128)this);

    /// <summary>Converts to a <see cref="BigInteger"/>. Never loses information.</summary>
    public BigInteger ToBigInteger() => Bits.ToSignedBigInteger();

    private static ulong SignFill(bool Negative)
        => Negative
            ? ulong.MaxValue
            : 0;

    private static UInt256 Extend(ulong Limb0, ulong Fill) => new(Limb0, Fill, Fill, Fill);

    private static UInt256 Extend(ulong Limb0, ulong Limb1, ulong Fill) => new(Limb0, Limb1, Fill, Fill);
}
