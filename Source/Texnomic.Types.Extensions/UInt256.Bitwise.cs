namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    // ───────────────────────────── Operators ─────────────────────────────

    /// <summary>Bitwise AND.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static UInt256 operator &(UInt256 Left, UInt256 Right)
        => new(Left.Limb0 & Right.Limb0, Left.Limb1 & Right.Limb1, Left.Limb2 & Right.Limb2, Left.Limb3 & Right.Limb3);

    /// <summary>Bitwise OR.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static UInt256 operator |(UInt256 Left, UInt256 Right)
        => new(Left.Limb0 | Right.Limb0, Left.Limb1 | Right.Limb1, Left.Limb2 | Right.Limb2, Left.Limb3 | Right.Limb3);

    /// <summary>Bitwise exclusive OR.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static UInt256 operator ^(UInt256 Left, UInt256 Right)
        => new(Left.Limb0 ^ Right.Limb0, Left.Limb1 ^ Right.Limb1, Left.Limb2 ^ Right.Limb2, Left.Limb3 ^ Right.Limb3);

    /// <summary>Bitwise complement: every bit flipped.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 operator ~(UInt256 Value)
        => new(~Value.Limb0, ~Value.Limb1, ~Value.Limb2, ~Value.Limb3);

    /// <summary>
    /// Shifts left. Like every fixed-width .NET integer, only the low eight bits of
    /// <paramref name="ShiftAmount"/> count, so a shift by 256 is a shift by 0. Use
    /// <see cref="ShiftLeft(int, UInt256)"/> for the EVM rule.
    /// </summary>
    /// <param name="Value">The value to shift.</param>
    /// <param name="ShiftAmount">The number of bits, taken modulo 256.</param>
    public static UInt256 operator <<(UInt256 Value, int ShiftAmount) => ShiftLeftCore(Value, ShiftAmount & (BitCount - 1));

    /// <summary>
    /// Shifts right, filling with zeros. Only the low eight bits of
    /// <paramref name="ShiftAmount"/> count. Use <see cref="ShiftRight(int, UInt256)"/> for the
    /// EVM rule.
    /// </summary>
    /// <param name="Value">The value to shift.</param>
    /// <param name="ShiftAmount">The number of bits, taken modulo 256.</param>
    public static UInt256 operator >>(UInt256 Value, int ShiftAmount) => ShiftRightCore(Value, ShiftAmount & (BitCount - 1));

    /// <summary>
    /// Shifts right, filling with zeros: on an unsigned type this is the same as <c>&gt;&gt;</c>.
    /// </summary>
    /// <param name="Value">The value to shift.</param>
    /// <param name="ShiftAmount">The number of bits, taken modulo 256.</param>
    public static UInt256 operator >>>(UInt256 Value, int ShiftAmount) => ShiftRightCore(Value, ShiftAmount & (BitCount - 1));

    // ───────────────────────────── Named bitwise ─────────────────────────────

    /// <summary>EVM <c>AND</c>: bitwise AND.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static UInt256 And(UInt256 Left, UInt256 Right) => Left & Right;

    /// <summary>EVM <c>OR</c>: bitwise OR.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static UInt256 Or(UInt256 Left, UInt256 Right) => Left | Right;

    /// <summary>EVM <c>XOR</c>: bitwise exclusive OR.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static UInt256 Xor(UInt256 Left, UInt256 Right) => Left ^ Right;

    /// <summary>EVM <c>NOT</c>: bitwise complement.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 Not(UInt256 Value) => ~Value;

    /// <summary>
    /// EVM <c>BYTE</c>: the byte at <paramref name="Index"/>, where index 0 is the most
    /// significant byte. An index of 32 or more gives zero.
    /// </summary>
    /// <param name="Index">The byte position counted from the most significant end.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="Index"/> is negative.</exception>
    public byte GetByte(int Index)
    {
        unchecked
        {
            ArgumentOutOfRangeException.ThrowIfNegative(Index);

            if (Index >= Size)
                return 0;

            var Position = Size - 1 - Index;

            return (byte)(GetLimb(Position >> 3) >> ((Position & 7) * 8));
        }
    }

    /// <summary>
    /// EVM <c>BYTE</c> with a 256-bit index, as the opcode takes it from the stack.
    /// </summary>
    /// <param name="Index">The byte position counted from the most significant end.</param>
    public byte GetByte(UInt256 Index)
        => Index.FitsUInt64 && Index.Limb0 < Size
            ? GetByte((int)Index.Limb0)
            : (byte)0;

    // ───────────────────────────── EVM shifts ─────────────────────────────
    //
    // The shift count comes first, as it does on the EVM stack (SHL, SHR and SAR pop the shift,
    // then the value) and as SignExtend takes its byte index first.

    /// <summary>EVM <c>SHL</c>: shifts left. A shift of 256 or more gives zero.</summary>
    /// <param name="Shift">The number of bits.</param>
    /// <param name="Value">The value to shift.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="Shift"/> is negative.</exception>
    public static UInt256 ShiftLeft(int Shift, UInt256 Value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(Shift);

        return Shift >= BitCount
            ? Zero
            : ShiftLeftCore(Value, Shift);
    }

    /// <summary>EVM <c>SHL</c> with a 256-bit shift, as the opcode takes it from the stack.</summary>
    /// <param name="Shift">The number of bits.</param>
    /// <param name="Value">The value to shift.</param>
    public static UInt256 ShiftLeft(UInt256 Shift, UInt256 Value)
        => Shift.FitsUInt64 && Shift.Limb0 < BitCount
            ? ShiftLeftCore(Value, (int)Shift.Limb0)
            : Zero;

    /// <summary>EVM <c>SHR</c>: shifts right, filling with zeros. A shift of 256 or more gives zero.</summary>
    /// <param name="Shift">The number of bits.</param>
    /// <param name="Value">The value to shift.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="Shift"/> is negative.</exception>
    public static UInt256 ShiftRight(int Shift, UInt256 Value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(Shift);

        return Shift >= BitCount
            ? Zero
            : ShiftRightCore(Value, Shift);
    }

    /// <summary>EVM <c>SHR</c> with a 256-bit shift, as the opcode takes it from the stack.</summary>
    /// <param name="Shift">The number of bits.</param>
    /// <param name="Value">The value to shift.</param>
    public static UInt256 ShiftRight(UInt256 Shift, UInt256 Value)
        => Shift.FitsUInt64 && Shift.Limb0 < BitCount
            ? ShiftRightCore(Value, (int)Shift.Limb0)
            : Zero;

    /// <summary>
    /// EVM <c>SAR</c>: shifts right, filling with copies of the sign bit (bit 255). A shift of
    /// 256 or more gives zero for a non-negative value and all ones for a negative one.
    /// </summary>
    /// <param name="Shift">The number of bits.</param>
    /// <param name="Value">The value to shift, read as two's complement.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="Shift"/> is negative.</exception>
    public static UInt256 ShiftRightArithmetic(int Shift, UInt256 Value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(Shift);

        if (Value.IsSignBitSet is false)
            return ShiftRight(Shift, Value);

        if (Shift >= BitCount)
            return MaxValue;

        if (Shift is 0)
            return Value;

        return ShiftRightCore(Value, Shift) | ShiftLeftCore(MaxValue, BitCount - Shift);
    }

    /// <summary>EVM <c>SAR</c> with a 256-bit shift, as the opcode takes it from the stack.</summary>
    /// <param name="Shift">The number of bits.</param>
    /// <param name="Value">The value to shift, read as two's complement.</param>
    public static UInt256 ShiftRightArithmetic(UInt256 Shift, UInt256 Value)
        => Shift.FitsUInt64 && Shift.Limb0 < BitCount
            ? ShiftRightArithmetic((int)Shift.Limb0, Value)
            : Value.IsSignBitSet
                ? MaxValue
                : Zero;

    /// <summary>Shifts left by 0 to 255 bits.</summary>
    private static UInt256 ShiftLeftCore(UInt256 Value, int Shift)
    {
        var (Result0, Result1, Result2, Result3) = (Shift >> 6) switch
        {
            0 => (Value.Limb0, Value.Limb1, Value.Limb2, Value.Limb3),
            1 => (0UL, Value.Limb0, Value.Limb1, Value.Limb2),
            2 => (0UL, 0UL, Value.Limb0, Value.Limb1),
            _ => (0UL, 0UL, 0UL, Value.Limb0),
        };

        var Bits = Shift & 63;

        if (Bits is 0)
            return new UInt256(Result0, Result1, Result2, Result3);

        var Rest = 64 - Bits;

        return new UInt256(
            Result0 << Bits,
            (Result1 << Bits) | (Result0 >> Rest),
            (Result2 << Bits) | (Result1 >> Rest),
            (Result3 << Bits) | (Result2 >> Rest));
    }

    /// <summary>Shifts right by 0 to 255 bits, filling with zeros.</summary>
    private static UInt256 ShiftRightCore(UInt256 Value, int Shift)
    {
        var (Result0, Result1, Result2, Result3) = (Shift >> 6) switch
        {
            0 => (Value.Limb0, Value.Limb1, Value.Limb2, Value.Limb3),
            1 => (Value.Limb1, Value.Limb2, Value.Limb3, 0UL),
            2 => (Value.Limb2, Value.Limb3, 0UL, 0UL),
            _ => (Value.Limb3, 0UL, 0UL, 0UL),
        };

        var Bits = Shift & 63;

        if (Bits is 0)
            return new UInt256(Result0, Result1, Result2, Result3);

        var Rest = 64 - Bits;

        return new UInt256(
            (Result0 >> Bits) | (Result1 << Rest),
            (Result1 >> Bits) | (Result2 << Rest),
            (Result2 >> Bits) | (Result3 << Rest),
            Result3 >> Bits);
    }
}
