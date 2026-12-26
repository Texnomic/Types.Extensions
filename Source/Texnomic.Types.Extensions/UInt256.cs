namespace Texnomic.Types.Extensions;

/// <summary>
/// An unsigned 256-bit integer: the Ethereum Virtual Machine word.
/// </summary>
/// <remarks>
/// <para>
/// The value is held in four <see cref="ulong"/> limbs, least significant first. The struct is
/// 32 bytes, immutable, and no arithmetic member allocates on the heap.
/// </para>
/// <para>
/// The type implements the <see cref="System.Numerics"/> generic math interfaces
/// (<see cref="IBinaryInteger{TSelf}"/>, <see cref="IUnsignedNumber{TSelf}"/>,
/// <see cref="IMinMaxValue{TSelf}"/>). Its operators keep the meaning they have on every other
/// fixed-width .NET integer: <c>+</c>, <c>-</c> and <c>*</c> wrap modulo 2^256 and throw
/// <see cref="OverflowException"/> in a <c>checked</c> context, the explicit conversions to
/// the built-in numeric types check the value in every context and throw
/// <see cref="OverflowException"/> when it does not fit (<see cref="ToUInt64"/> and
/// <see cref="ToUInt128"/> keep the low bits instead),
/// <c>/</c> and <c>%</c> throw <see cref="DivideByZeroException"/> on a zero divisor, and the
/// shift operators mask the shift count to the range 0 to 255. The named methods
/// (<see cref="Add"/>, <see cref="Subtract"/>, <see cref="Multiply"/> and the rest) always
/// follow the EVM and never throw on overflow, whatever the context.
/// </para>
/// <para>
/// Where the Ethereum Virtual Machine differs, the behaviour lives in a named method:
/// <see cref="Divide"/> and <see cref="Mod"/> return zero on a zero divisor,
/// <see cref="ShiftLeft"/>, <see cref="ShiftRight"/> and
/// <see cref="ShiftRightArithmetic"/> saturate at a count of 256, and the signed
/// and modular opcodes (<see cref="SignedDivide"/>, <see cref="SignedMod"/>,
/// <see cref="AddMod"/>, <see cref="MulMod"/>, <see cref="SignExtend"/>,
/// <see cref="SignedLessThan"/>, <see cref="SignedGreaterThan"/>) have no operator at all.
/// </para>
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct UInt256
    : IBinaryInteger<UInt256>,
      IUnsignedNumber<UInt256>,
      IMinMaxValue<UInt256>
{
    /// <summary>The number of bytes in the big-endian encoding of a value: 32.</summary>
    public const int Size = 32;

    private const int BitCount = 256;

    private const int LimbCount = 4;

    private readonly ulong Limb0;

    private readonly ulong Limb1;

    private readonly ulong Limb2;

    private readonly ulong Limb3;

    /// <summary>Creates a value from its four 64-bit limbs, least significant first.</summary>
    /// <param name="Limb0">Bits 0 to 63.</param>
    /// <param name="Limb1">Bits 64 to 127.</param>
    /// <param name="Limb2">Bits 128 to 191.</param>
    /// <param name="Limb3">Bits 192 to 255.</param>
    public UInt256(ulong Limb0, ulong Limb1, ulong Limb2, ulong Limb3)
    {
        this.Limb0 = Limb0;

        this.Limb1 = Limb1;

        this.Limb2 = Limb2;

        this.Limb3 = Limb3;
    }

    /// <summary>Creates a value from an unsigned 64-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public UInt256(ulong Value) : this(Value, 0, 0, 0)
    {
    }

    /// <summary>Creates a value from an unsigned 128-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public UInt256(UInt128 Value) : this(unchecked((ulong)Value), unchecked((ulong)(Value >> 64)), 0, 0)
    {
    }

    /// <summary>Creates a value from its upper and lower 128-bit halves.</summary>
    /// <param name="Upper">Bits 128 to 255.</param>
    /// <param name="Lower">Bits 0 to 127.</param>
    public UInt256(UInt128 Upper, UInt128 Lower)
        : this(unchecked((ulong)Lower), unchecked((ulong)(Lower >> 64)), unchecked((ulong)Upper), unchecked((ulong)(Upper >> 64)))
    {
    }

    /// <summary>
    /// Creates a value from big-endian bytes. Input shorter than 32 bytes is left-padded with
    /// zeros, so an empty span is zero.
    /// </summary>
    /// <param name="Bytes">Up to 32 big-endian bytes.</param>
    /// <exception cref="ArgumentException"><paramref name="Bytes"/> is longer than 32 bytes.</exception>
    public UInt256(ReadOnlySpan<byte> Bytes)
    {
        if (Bytes.Length > Size)
            throw new ArgumentException($"A {nameof(UInt256)} Takes At Most {Size} Bytes, Got {Bytes.Length}.", nameof(Bytes));

        Span<byte> Buffer = stackalloc byte[Size];

        Buffer.Clear();

        Bytes.CopyTo(Buffer[(Size - Bytes.Length)..]);

        Limb3 = BinaryPrimitives.ReadUInt64BigEndian(Buffer);

        Limb2 = BinaryPrimitives.ReadUInt64BigEndian(Buffer[8..]);

        Limb1 = BinaryPrimitives.ReadUInt64BigEndian(Buffer[16..]);

        Limb0 = BinaryPrimitives.ReadUInt64BigEndian(Buffer[24..]);
    }

    /// <summary>The value 0.</summary>
    public static UInt256 Zero => default;

    /// <summary>The value 1.</summary>
    public static UInt256 One => new(1, 0, 0, 0);

    /// <summary>The smallest value: 0.</summary>
    public static UInt256 MinValue => default;

    /// <summary>The largest value: 2^256 - 1, every bit set.</summary>
    public static UInt256 MaxValue => new(ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue);

    /// <summary>Whether the value is 0, as the EVM <c>ISZERO</c> opcode reports it.</summary>
    public bool IsZero => (Limb0 | Limb1 | Limb2 | Limb3) is 0;

    /// <summary>
    /// Whether bit 255 is set: the value is negative when the word is read as a two's
    /// complement signed integer, as <c>SDIV</c>, <c>SLT</c> and <c>SAR</c> read it. The type
    /// itself is unsigned, so this is not called "is negative".
    /// </summary>
    public bool IsSignBitSet => (Limb3 >> 63) is 1;

    private bool FitsUInt64 => (Limb1 | Limb2 | Limb3) is 0;

    private bool FitsUInt128 => (Limb2 | Limb3) is 0;

    private UInt128 Lower => new(Limb1, Limb0);

    // ───────────────────────────── Bytes ─────────────────────────────

    /// <summary>Writes the value as exactly 32 big-endian bytes.</summary>
    /// <param name="Destination">The buffer to write to.</param>
    /// <param name="BytesWritten">32 on success, otherwise 0.</param>
    /// <returns><c>false</c> when <paramref name="Destination"/> is shorter than 32 bytes.</returns>
    public bool TryWriteBytes(Span<byte> Destination, out int BytesWritten)
        => TryWriteBigEndian(Destination, out BytesWritten);

    /// <summary>Returns the value as a new array of exactly 32 big-endian bytes.</summary>
    public byte[] ToBytes()
    {
        var Bytes = new byte[Size];

        WriteBigEndian(Bytes);

        return Bytes;
    }

    private void WriteBigEndian(Span<byte> Destination)
    {
        BinaryPrimitives.WriteUInt64BigEndian(Destination, Limb3);

        BinaryPrimitives.WriteUInt64BigEndian(Destination[8..], Limb2);

        BinaryPrimitives.WriteUInt64BigEndian(Destination[16..], Limb1);

        BinaryPrimitives.WriteUInt64BigEndian(Destination[24..], Limb0);
    }

    // ───────────────────────────── Conversions ─────────────────────────────

    /// <summary>Widens an unsigned 64-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static implicit operator UInt256(ulong Value) => new(Value);

    /// <summary>Widens an unsigned 128-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static implicit operator UInt256(UInt128 Value) => new(Value);

    /// <summary>Converts to a <see cref="BigInteger"/>. Never loses information.</summary>
    /// <param name="Value">The value to convert.</param>
    public static implicit operator BigInteger(UInt256 Value) => Value.ToBigInteger();

    // The explicit conversions out of this type check the value in every context, checked or
    // not, as the conversions out of BigInteger do: a value that does not fit throws, and no
    // cast truncates. Each built-in numeric type has its own operator, so that no cast goes
    // through a wider one and then narrows silently. The same holds for the casts in from
    // float, double and decimal, which would otherwise go through ulong. ToUInt64 and
    // ToUInt128, and the generic CreateTruncating, are the ways to keep only the low bits.

    /// <summary>Converts to <see cref="sbyte"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="sbyte"/>, in any context.</exception>
    public static explicit operator sbyte(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)sbyte.MaxValue
            ? (sbyte)Value.Limb0
            : throw Overflow(nameof(SByte));

    /// <summary>Converts to <see cref="byte"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="byte"/>, in any context.</exception>
    public static explicit operator byte(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)byte.MaxValue
            ? (byte)Value.Limb0
            : throw Overflow(nameof(Byte));

    /// <summary>Converts to <see cref="short"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="short"/>, in any context.</exception>
    public static explicit operator short(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)short.MaxValue
            ? (short)Value.Limb0
            : throw Overflow(nameof(Int16));

    /// <summary>Converts to <see cref="ushort"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="ushort"/>, in any context.</exception>
    public static explicit operator ushort(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)ushort.MaxValue
            ? (ushort)Value.Limb0
            : throw Overflow(nameof(UInt16));

    /// <summary>Converts to <see cref="int"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="int"/>, in any context.</exception>
    public static explicit operator int(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)int.MaxValue
            ? (int)Value.Limb0
            : throw Overflow(nameof(Int32));

    /// <summary>Converts to <see cref="uint"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="uint"/>, in any context.</exception>
    public static explicit operator uint(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)uint.MaxValue
            ? (uint)Value.Limb0
            : throw Overflow(nameof(UInt32));

    /// <summary>Converts to <see cref="long"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="long"/>, in any context.</exception>
    public static explicit operator long(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)long.MaxValue
            ? (long)Value.Limb0
            : throw Overflow(nameof(Int64));

    /// <summary>Converts to <see cref="nint"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="nint"/> on this process, in any context.</exception>
    public static explicit operator nint(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= (ulong)nint.MaxValue
            ? (nint)Value.Limb0
            : throw Overflow(nameof(IntPtr));

    /// <summary>Converts to <see cref="nuint"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="nuint"/> on this process, in any context.</exception>
    public static explicit operator nuint(UInt256 Value)
        => Value.FitsUInt64 && Value.Limb0 <= nuint.MaxValue
            ? (nuint)Value.Limb0
            : throw Overflow(nameof(UIntPtr));

    /// <summary>Converts to <see cref="ulong"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> needs more than 64 bits, in any context.</exception>
    public static explicit operator ulong(UInt256 Value)
        => Value.FitsUInt64
            ? Value.Limb0
            : throw Overflow(nameof(UInt64));

    /// <summary>Converts to <see cref="Int128"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="Int128"/>, in any context.</exception>
    public static explicit operator Int128(UInt256 Value)
        => Value.FitsUInt128 && (Value.Limb1 >> 63) is 0
            ? (Int128)Value.Lower
            : throw Overflow(nameof(Int128));

    /// <summary>Converts to <see cref="UInt128"/> by value.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> needs more than 128 bits, in any context.</exception>
    public static explicit operator UInt128(UInt256 Value)
        => Value.FitsUInt128
            ? Value.Lower
            : throw Overflow(nameof(UInt128));

    /// <summary>
    /// Converts to <see cref="float"/> as the conversion from <see cref="BigInteger"/> does: the
    /// nearest representable value, which is infinity for a magnitude beyond the range of
    /// <see cref="float"/> (about 3.4e38). Never throws. Allocates.
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    public static explicit operator float(UInt256 Value) => (float)Value.ToBigInteger();

    /// <summary>
    /// Converts to the nearest <see cref="double"/>, as the conversion from
    /// <see cref="BigInteger"/> does. Every value of this type is within the range of
    /// <see cref="double"/>, so the result is finite. Never throws. Allocates.
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    public static explicit operator double(UInt256 Value) => (double)Value.ToBigInteger();

    /// <summary>Converts to <see cref="decimal"/> by value. Allocates.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is above the range of <see cref="decimal"/>, in any context.</exception>
    public static explicit operator decimal(UInt256 Value) => (decimal)Value.ToBigInteger();

    // Do not remove one of these three operators alone. Casts that must not compile, such as
    // (UInt256)IntValue, (UInt256)LongValue and (UInt256)(-1), are rejected only because the
    // compiler finds the float and decimal operators both applicable and cannot choose
    // (CS0457). With the decimal operator gone they would compile through float, and with the
    // float and double operators gone the casts from a floating value would again go through
    // ulong and lose the value silently. See docs/decisions/0003-int256.md.

    /// <summary>
    /// Converts a <see cref="float"/> by value, as the conversion to <see cref="BigInteger"/>
    /// does: the fraction is dropped (truncation toward zero).
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is not a number, is infinite, or is outside the range 0 to 2^256 - 1 once truncated, in any context.</exception>
    public static explicit operator UInt256(float Value) => FromBigInteger((BigInteger)Value);

    /// <summary>
    /// Converts a <see cref="double"/> by value, as the conversion to <see cref="BigInteger"/>
    /// does: the fraction is dropped (truncation toward zero).
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is not a number, is infinite, or is outside the range 0 to 2^256 - 1 once truncated, in any context.</exception>
    public static explicit operator UInt256(double Value) => FromBigInteger((BigInteger)Value);

    /// <summary>
    /// Converts a <see cref="decimal"/> by value, as the conversion to <see cref="BigInteger"/>
    /// does: the fraction is dropped (truncation toward zero).
    /// </summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is outside the range 0 to 2^256 - 1 once truncated, in any context.</exception>
    public static explicit operator UInt256(decimal Value) => FromBigInteger((BigInteger)Value);

    /// <summary>Converts a <see cref="BigInteger"/> in the range 0 to 2^256 - 1.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative or needs more than 256 bits.</exception>
    public static explicit operator UInt256(BigInteger Value) => FromBigInteger(Value);

    /// <summary>
    /// Converts a signed integer that is not negative. This is a method and not a conversion
    /// operator on purpose: an operator from <see cref="int"/> or <see cref="long"/> makes a
    /// cast from <see cref="uint"/>, <see cref="ushort"/>, <see cref="byte"/> or
    /// <see cref="char"/> ambiguous with the implicit conversion from <see cref="ulong"/>.
    /// </summary>
    /// <param name="Value">The value to convert; an <see cref="int"/> widens to it.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative.</exception>
    public static UInt256 FromInt64(long Value)
        => Value >= 0
            ? new UInt256((ulong)Value)
            : throw new OverflowException($"A Negative Value Does Not Fit In A {nameof(UInt256)}.");

    /// <summary>Widens an unsigned 64-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static UInt256 FromUInt64(ulong Value) => new(Value);

    /// <summary>Widens an unsigned 128-bit integer.</summary>
    /// <param name="Value">The value to widen.</param>
    public static UInt256 FromUInt128(UInt128 Value) => new(Value);

    /// <summary>Converts a <see cref="BigInteger"/> in the range 0 to 2^256 - 1.</summary>
    /// <param name="Value">The value to convert.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is negative or needs more than 256 bits.</exception>
    public static UInt256 FromBigInteger(BigInteger Value)
    {
        if (Value.Sign < 0 || Value.GetByteCount(isUnsigned: true) > Size)
            throw new OverflowException($"The Value Does Not Fit In A {nameof(UInt256)}.");

        Span<byte> Buffer = stackalloc byte[Size];

        Value.TryWriteBytes(Buffer, out var BytesWritten, isUnsigned: true, isBigEndian: true);

        return new UInt256(Buffer[..BytesWritten]);
    }

    private static OverflowException Overflow(string Target) => new($"The Value Does Not Fit In A {Target}.");

    /// <summary>
    /// Returns the low 64 bits, discarding the rest: this truncates and never throws, where
    /// the cast to <see cref="ulong"/> throws for a value that does not fit.
    /// </summary>
    public ulong ToUInt64() => Limb0;

    /// <summary>
    /// Returns the low 128 bits, discarding the rest: this truncates and never throws, where
    /// the cast to <see cref="UInt128"/> throws for a value that does not fit.
    /// </summary>
    public UInt128 ToUInt128() => Lower;

    /// <summary>
    /// Converts to an <see cref="int"/>, giving <see cref="int.MaxValue"/> for every value that
    /// does not fit. The result is never negative and never smaller than the value it stands for.
    /// </summary>
    /// <remarks>
    /// This is the way to pass a count or index that was popped from the EVM stack as a word to
    /// <see cref="ShiftLeft"/>, <see cref="ShiftRight"/>, <see cref="ShiftRightArithmetic"/>,
    /// <see cref="SignExtend"/> or <see cref="GetByte(int)"/>. Those methods treat any count of
    /// 256 or more, or any index of 31 or 32 or more, the same way, so a saturated count gives
    /// the result the EVM defines for the original word. Do not use
    /// <see cref="ToUInt64"/> for this: it keeps only the low bits, which turns a huge count
    /// such as 2^64 + 1 into a shift by one; and a cast throws for a count that does not fit.
    /// </remarks>
    public int ToInt32Saturating()
        => FitsUInt64 && Limb0 <= int.MaxValue
            ? (int)Limb0
            : int.MaxValue;

    /// <summary>
    /// Narrows to an <see cref="int"/> and reports whether the value fits. Use this where a
    /// value that does not fit is an error to handle, such as a memory offset, a length or a
    /// jump destination. For a shift count or byte index, where "too large" has a defined
    /// result, use <see cref="ToInt32Saturating"/> instead.
    /// </summary>
    /// <param name="Result">The value, or zero when it does not fit.</param>
    /// <returns><c>false</c> when the value is larger than <see cref="int.MaxValue"/>.</returns>
    public bool TryToInt32(out int Result)
    {
        if (FitsUInt64 is false || Limb0 > int.MaxValue)
        {
            Result = 0;

            return false;
        }

        Result = (int)Limb0;

        return true;
    }

    /// <summary>Narrows to a <see cref="long"/> and reports whether the value fits.</summary>
    /// <param name="Result">The value, or zero when it does not fit.</param>
    /// <returns><c>false</c> when the value is larger than <see cref="long.MaxValue"/>.</returns>
    public bool TryToInt64(out long Result)
    {
        if (FitsUInt64 is false || Limb0 > long.MaxValue)
        {
            Result = 0;

            return false;
        }

        Result = (long)Limb0;

        return true;
    }

    /// <summary>Narrows to a <see cref="ulong"/> and reports whether the value fits.</summary>
    /// <param name="Result">The value, or zero when it does not fit.</param>
    /// <returns><c>false</c> when the value needs more than 64 bits.</returns>
    public bool TryToUInt64(out ulong Result)
    {
        Result = FitsUInt64
            ? Limb0
            : 0;

        return FitsUInt64;
    }

    /// <summary>
    /// Converts to a signed <see cref="BigInteger"/> by reading the word as a 256-bit two's
    /// complement integer: a value with <see cref="IsSignBitSet"/> comes out negative, down to
    /// -2^255. This is how <c>SDIV</c>, <c>SLT</c> and <c>SAR</c> see the word, and it is meant
    /// for display and tracing.
    /// </summary>
    public BigInteger ToSignedBigInteger()
        => IsSignBitSet
            ? ToBigInteger() - Modulus256
            : ToBigInteger();

    /// <summary>Converts to a <see cref="BigInteger"/>. Never loses information.</summary>
    public BigInteger ToBigInteger()
    {
        Span<byte> Buffer = stackalloc byte[Size];

        WriteBigEndian(Buffer);

        return new BigInteger(Buffer, isUnsigned: true, isBigEndian: true);
    }

    // ───────────────────────────── Limb access ─────────────────────────────

    private ulong GetLimb(int Index)
        => Index switch
        {
            0 => Limb0,
            1 => Limb1,
            2 => Limb2,
            _ => Limb3,
        };

    private bool TestBit(int Index) => ((GetLimb(Index >> 6) >> (Index & 63)) & 1) is 1;

    private int CountLeadingZeros()
        => Limb3 is not 0
            ? BitOperations.LeadingZeroCount(Limb3)
            : Limb2 is not 0
                ? 64 + BitOperations.LeadingZeroCount(Limb2)
                : Limb1 is not 0
                    ? 128 + BitOperations.LeadingZeroCount(Limb1)
                    : 192 + BitOperations.LeadingZeroCount(Limb0);

    private int CountTrailingZeros()
        => Limb0 is not 0
            ? BitOperations.TrailingZeroCount(Limb0)
            : Limb1 is not 0
                ? 64 + BitOperations.TrailingZeroCount(Limb1)
                : Limb2 is not 0
                    ? 128 + BitOperations.TrailingZeroCount(Limb2)
                    : 192 + BitOperations.TrailingZeroCount(Limb3);
}
