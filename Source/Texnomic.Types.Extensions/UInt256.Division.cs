namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    /// <summary>
    /// Divides two values whose divisor is known to be non-zero, taking the hardware and
    /// <see cref="UInt128"/> paths where the operands are small enough.
    /// </summary>
    private static void DivideRemainder(in UInt256 Dividend, in UInt256 Divisor, out UInt256 Quotient, out UInt256 Remainder)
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

        Span<ulong> NumeratorLimbs = [Dividend.Limb0, Dividend.Limb1, Dividend.Limb2, Dividend.Limb3];

        Span<ulong> QuotientLimbs = stackalloc ulong[LimbCount];

        Remainder = DivideLimbs(NumeratorLimbs, Divisor, QuotientLimbs);

        Quotient = new UInt256(QuotientLimbs[0], QuotientLimbs[1], QuotientLimbs[2], QuotientLimbs[3]);
    }

    /// <summary>
    /// Long division of a little-endian number of up to eight 64-bit limbs by a non-zero
    /// divisor (Knuth, The Art of Computer Programming, volume 2, algorithm D). Returns the
    /// remainder, and writes the quotient to <paramref name="Quotient"/> unless that span is
    /// empty, which is how the modular operations skip it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each quotient limb is estimated without a hardware division. The divisor's top limb is
    /// normalised and inverted once (<see cref="Reciprocal"/>), and every estimate is then two
    /// multiplications (<see cref="DivideTwoLimbs(ulong, ulong, ulong, ulong, out ulong)"/>). Only 64-bit multiplication with a
    /// 128-bit product is needed, so the same code runs on every processor.
    /// </para>
    /// <para>
    /// Locals are not zeroed: every element of the working buffers is written before it is read.
    /// </para>
    /// </remarks>
    [SkipLocalsInit]
    private static UInt256 DivideLimbs(ReadOnlySpan<ulong> Numerator, in UInt256 Divisor, Span<ulong> Quotient)
    {
        unchecked
        {
            Quotient.Clear();

            var NumeratorLength = Numerator.Length;

            while (NumeratorLength > 0 && Numerator[NumeratorLength - 1] is 0)
                NumeratorLength--;

            var DivisorLength = LimbCount - (Divisor.CountLeadingZeros() >> 6);

            Span<ulong> Rests = stackalloc ulong[LimbCount];

            Rests.Clear();

            // A numerator shorter than the divisor is its own remainder, and fits four limbs.
            if (NumeratorLength < DivisorLength)
            {
                Numerator[..NumeratorLength].CopyTo(Rests);

                return new UInt256(Rests[0], Rests[1], Rests[2], Rests[3]);
            }

            // Normalise: shift both operands left until the divisor's top bit is set. The
            // reciprocal needs that, and it keeps each quotient estimate at most two too large.
            var Shift = BitOperations.LeadingZeroCount(Divisor.GetLimb(DivisorLength - 1));

            Span<ulong> Divisors = stackalloc ulong[LimbCount];

            Span<ulong> Working = stackalloc ulong[(LimbCount * 2) + 1];

            for (var Index = DivisorLength - 1; Index > 0; Index--)
                Divisors[Index] = ShiftLimbPairLeft(Divisor.GetLimb(Index), Divisor.GetLimb(Index - 1), Shift);

            Divisors[0] = Divisor.Limb0 << Shift;

            Working[NumeratorLength] = ShiftLimbPairLeft(0, Numerator[NumeratorLength - 1], Shift);

            for (var Index = NumeratorLength - 1; Index > 0; Index--)
                Working[Index] = ShiftLimbPairLeft(Numerator[Index], Numerator[Index - 1], Shift);

            Working[0] = Numerator[0] << Shift;

            var Top = Divisors[DivisorLength - 1];

            // The reciprocal costs one division, so it pays only when there are at least two
            // quotient limbs to estimate. A single limb is divided directly. (The one-limb
            // divisor path below always uses the reciprocal.)
            var Single = DivisorLength > 1 && NumeratorLength == DivisorLength;

            var Inverse = Single
                ? 0UL
                : Reciprocal(Top);

            if (DivisorLength is 1)
            {
                // One-limb divisor: plain short division, the running remainder is one limb.
                var Rest = Working[NumeratorLength];

                for (var Index = NumeratorLength - 1; Index >= 0; Index--)
                {
                    var Digit = DivideTwoLimbs(Rest, Working[Index], Top, Inverse, out Rest);

                    if (Index < Quotient.Length)
                        Quotient[Index] = Digit;
                }

                return new UInt256(Rest >> Shift);
            }

            var Second = Divisors[DivisorLength - 2];

            for (var Position = NumeratorLength - DivisorLength; Position >= 0; Position--)
            {
                var High = Working[Position + DivisorLength];
                var Low = Working[Position + DivisorLength - 1];
                var Next = Working[Position + DivisorLength - 2];

                // Estimate one quotient limb from the top two limbs of the running remainder.
                // The remainder's top limb never exceeds the divisor's; when they are equal the
                // true digit would overflow, so the estimate starts at the largest limb. Settled
                // means the rest no longer fits a limb, at which point the estimate is close
                // enough for the subtraction below.
                ulong Estimate;
                ulong Rest;
                bool Settled;

                if (High >= Top)
                {
                    Estimate = ulong.MaxValue;
                    Rest = Low + Top;
                    Settled = Rest < Low;
                }
                else
                {
                    Estimate = Single
                        ? DivideTwoLimbs(High, Low, Top, out Rest)
                        : DivideTwoLimbs(High, Low, Top, Inverse, out Rest);

                    Settled = false;
                }

                while (Settled is false)
                {
                    var CheckHigh = Math.BigMul(Estimate, Second, out var CheckLow);

                    if (CheckHigh < Rest || (CheckHigh == Rest && CheckLow <= Next))
                        break;

                    Estimate--;
                    Rest += Top;
                    Settled = Rest < Top;
                }

                // Multiply and subtract: Working[Position..] -= Estimate * Divisors.
                var Carry = 0UL;

                for (var Index = 0; Index < DivisorLength; Index++)
                {
                    var ProductHigh = Math.BigMul(Estimate, Divisors[Index], out var ProductLow);

                    ProductLow += Carry;
                    ProductHigh += ProductLow < Carry ? 1UL : 0UL;

                    var Current = Working[Index + Position];

                    Working[Index + Position] = Current - ProductLow;

                    Carry = ProductHigh + (Current < ProductLow ? 1UL : 0UL);
                }

                var Last = Working[Position + DivisorLength];

                Working[Position + DivisorLength] = Last - Carry;

                // The estimate was one too large: add the divisor back.
                if (Last < Carry)
                {
                    Estimate--;

                    var AddCarry = 0UL;

                    for (var Index = 0; Index < DivisorLength; Index++)
                        Working[Index + Position] = AddLimb(Working[Index + Position], Divisors[Index], ref AddCarry);

                    Working[Position + DivisorLength] += AddCarry;
                }

                if (Position < Quotient.Length)
                    Quotient[Position] = Estimate;
            }

            for (var Index = 0; Index < DivisorLength; Index++)
                Rests[Index] = ShiftLimbPairRight(Working[Index + 1], Working[Index], Shift);

            return new UInt256(Rests[0], Rests[1], Rests[2], Rests[3]);
        }
    }

    /// <summary>
    /// Returns the reciprocal of a normalised divisor (top bit set):
    /// <c>floor((2^128 - 1) / Divisor) - 2^64</c>. This is the one true division of a long
    /// division; <see cref="DivideTwoLimbs(ulong, ulong, ulong, ulong, out ulong)"/> uses the result for every quotient limb.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Reciprocal(ulong Divisor)
        => unchecked((ulong)(new UInt128(~Divisor, ulong.MaxValue) / Divisor));

    /// <summary>
    /// Divides the two-limb value <c>High:Low</c> by a normalised divisor using its
    /// <see cref="Reciprocal"/>, where <paramref name="High"/> is smaller than the divisor so
    /// the quotient fits one limb.
    /// </summary>
    /// <remarks>
    /// Algorithm 4 of Niels Möller and Torbjörn Granlund, "Improved Division by Invariant
    /// Integers", IEEE Transactions on Computers 60 (2011): a multiplication by the reciprocal
    /// gives a quotient that is at most one off in either direction, and two comparisons fix it.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong DivideTwoLimbs(ulong High, ulong Low, ulong Divisor, ulong Inverse, out ulong Rest)
    {
        unchecked
        {
            var Digit = Math.BigMul(Inverse, High, out var Fraction);

            Fraction += Low;
            Digit += High + 1 + (Fraction < Low ? 1UL : 0UL);

            var Candidate = Low - (Digit * Divisor);

            if (Candidate > Fraction)
            {
                Digit--;
                Candidate += Divisor;
            }

            if (Candidate >= Divisor)
            {
                Digit++;
                Candidate -= Divisor;
            }

            Rest = Candidate;

            return Digit;
        }
    }

    /// <summary>
    /// Divides the two-limb value <c>High:Low</c> by <paramref name="Divisor"/> with one true
    /// division, where <paramref name="High"/> is smaller than the divisor so the quotient
    /// fits one limb. Used when a long division has a single quotient limb.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong DivideTwoLimbs(ulong High, ulong Low, ulong Divisor, out ulong Rest)
    {
        unchecked
        {
            var Digit = (ulong)(new UInt128(High, Low) / Divisor);

            Rest = Low - (Digit * Divisor);

            return Digit;
        }
    }

    /// <summary>
    /// Returns the upper limb of the two-limb value <c>High:Low</c> shifted left by
    /// <paramref name="Shift"/> bits (0 to 63).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong ShiftLimbPairLeft(ulong High, ulong Low, int Shift)
        => Shift is 0
            ? High
            : (High << Shift) | (Low >> (64 - Shift));

    /// <summary>
    /// Returns the lower limb of the two-limb value <c>High:Low</c> shifted right by
    /// <paramref name="Shift"/> bits (0 to 63).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong ShiftLimbPairRight(ulong High, ulong Low, int Shift)
        => Shift is 0
            ? Low
            : (Low >> Shift) | (High << (64 - Shift));
}
