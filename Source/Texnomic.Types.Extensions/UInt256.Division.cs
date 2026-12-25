namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    /// <summary>
    /// Divides two values whose divisor is known to be non-zero, taking the hardware and
    /// <see cref="UInt128"/> paths where the operands are small enough.
    /// </summary>
    private static void DivideRemainder(UInt256 Dividend, UInt256 Divisor, out UInt256 Quotient, out UInt256 Remainder)
    {
        if (Dividend.FitsUInt64 && Divisor.FitsUInt64)
        {
            var (Whole, Rest) = Math.DivRem(Dividend.Limb0, Divisor.Limb0);

            Quotient = new UInt256(Whole);

            Remainder = new UInt256(Rest);

            return;
        }

        if (Dividend < Divisor)
        {
            Quotient = Zero;

            Remainder = Dividend;

            return;
        }

        if (Dividend.FitsUInt128 && Divisor.FitsUInt128)
        {
            var (Whole, Rest) = UInt128.DivRem(Dividend.Lower, Divisor.Lower);

            Quotient = new UInt256(Whole);

            Remainder = new UInt256(Rest);

            return;
        }

        Span<uint> NumeratorWords = stackalloc uint[WordCount];

        Span<uint> DenominatorWords = stackalloc uint[WordCount];

        Span<uint> QuotientWords = stackalloc uint[WordCount];

        Span<uint> RemainderWords = stackalloc uint[WordCount];

        Dividend.CopyWordsTo(NumeratorWords);

        Divisor.CopyWordsTo(DenominatorWords);

        DivideWords(NumeratorWords, DenominatorWords, QuotientWords, RemainderWords);

        Quotient = FromWords(QuotientWords);

        Remainder = FromWords(RemainderWords);
    }

    /// <summary>
    /// Long division on little-endian 32-bit words (Knuth, The Art of Computer Programming,
    /// volume 2, algorithm D). 32-bit words keep every two-word-by-one-word step inside a
    /// hardware 64-bit division.
    /// </summary>
    /// <param name="Numerator">Up to 16 words.</param>
    /// <param name="Denominator">Up to 8 words, not all zero.</param>
    /// <param name="Quotient">At least as long as <paramref name="Numerator"/>.</param>
    /// <param name="Remainder">At least as long as <paramref name="Denominator"/>.</param>
    private static void DivideWords(ReadOnlySpan<uint> Numerator, ReadOnlySpan<uint> Denominator, Span<uint> Quotient, Span<uint> Remainder)
    {
        unchecked
        {
            Quotient.Clear();

            Remainder.Clear();

            var NumeratorLength = SignificantLength(Numerator);

            var DenominatorLength = SignificantLength(Denominator);

            if (NumeratorLength < DenominatorLength)
            {
                Numerator[..NumeratorLength].CopyTo(Remainder);

                return;
            }

            if (DenominatorLength is 1)
            {
                var Divisor = (ulong)Denominator[0];

                var Rest = 0UL;

                for (var Index = NumeratorLength - 1; Index >= 0; Index--)
                {
                    var Current = (Rest << 32) | Numerator[Index];

                    Quotient[Index] = (uint)(Current / Divisor);
                    Rest = Current % Divisor;
                }

                Remainder[0] = (uint)Rest;

                return;
            }

            // Normalise: shift both operands left until the divisor's top bit is set, so each
            // quotient estimate is at most two too large.
            var Shift = BitOperations.LeadingZeroCount(Denominator[DenominatorLength - 1]);

            Span<uint> Divisors = stackalloc uint[WordCount];

            Span<uint> Working = stackalloc uint[(WordCount * 2) + 1];

            for (var Index = DenominatorLength - 1; Index > 0; Index--)
                Divisors[Index] = ShiftPairLeft(Denominator[Index], Denominator[Index - 1], Shift);

            Divisors[0] = Denominator[0] << Shift;

            Working[NumeratorLength] = ShiftPairLeft(0, Numerator[NumeratorLength - 1], Shift);

            for (var Index = NumeratorLength - 1; Index > 0; Index--)
                Working[Index] = ShiftPairLeft(Numerator[Index], Numerator[Index - 1], Shift);

            Working[0] = Numerator[0] << Shift;

            var Top = (ulong)Divisors[DenominatorLength - 1];

            var Second = (ulong)Divisors[DenominatorLength - 2];

            for (var Position = NumeratorLength - DenominatorLength; Position >= 0; Position--)
            {
                // Estimate one quotient word from the top two words of the running remainder.
                var Leading = ((ulong)Working[Position + DenominatorLength] << 32) | Working[Position + DenominatorLength - 1];

                var Estimate = Leading / Top;
                var Rest = Leading % Top;

                while (Estimate > uint.MaxValue || Estimate * Second > ((Rest << 32) | Working[Position + DenominatorLength - 2]))
                {
                    Estimate--;
                    Rest += Top;

                    if (Rest > uint.MaxValue)
                        break;
                }

                // Multiply and subtract: Working[Position..] -= Estimate * Divisors.
                var Borrow = 0L;
                long Difference;

                for (var Index = 0; Index < DenominatorLength; Index++)
                {
                    var Product = Estimate * Divisors[Index];

                    Difference = Working[Index + Position] - Borrow - (long)(Product & uint.MaxValue);

                    Working[Index + Position] = (uint)Difference;

                    Borrow = (long)(Product >> 32) - (Difference >> 32);
                }

                Difference = Working[Position + DenominatorLength] - Borrow;

                Working[Position + DenominatorLength] = (uint)Difference;

                // The estimate was one too large: add the divisor back.
                if (Difference < 0)
                {
                    Estimate--;

                    var Carry = 0UL;

                    for (var Index = 0; Index < DenominatorLength; Index++)
                    {
                        var Sum = (ulong)Working[Index + Position] + Divisors[Index] + Carry;

                        Working[Index + Position] = (uint)Sum;

                        Carry = Sum >> 32;
                    }

                    Working[Position + DenominatorLength] += (uint)Carry;
                }

                Quotient[Position] = (uint)Estimate;
            }

            for (var Index = 0; Index < DenominatorLength; Index++)
                Remainder[Index] = (uint)((((ulong)Working[Index + 1] << 32) | Working[Index]) >> Shift);
        }
    }

    /// <summary>
    /// Returns the upper word of the two-word value <c>High:Low</c> shifted left by
    /// <paramref name="Shift"/> bits (0 to 31).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint ShiftPairLeft(uint High, uint Low, int Shift)
        => unchecked((uint)(((((ulong)High << 32) | Low) << Shift) >> 32));

    private static int SignificantLength(ReadOnlySpan<uint> Words)
    {
        var Length = Words.Length;

        while (Length > 0 && Words[Length - 1] is 0)
            Length--;

        return Length;
    }
}
