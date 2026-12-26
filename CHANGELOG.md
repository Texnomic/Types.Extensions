# Changelog

All notable changes to this project are documented in this file. The format
follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this
project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

The next version is intended to be **2.0.0**, because of the breaking changes below. The version property itself has not been changed yet.

### Breaking
- `ToInt256` (on `byte[]`, `ReadOnlySpan<byte>`, `Span<byte>`), `HexToInt256` (on `string`, `ReadOnlySpan<char>`) and `Utf8JsonReader.GetHexInt256` return `Int256` instead of `BigInteger`. `Int256` converts implicitly to `BigInteger`, so a declaration typed as `BigInteger` still compiles and keeps its value. For a caller that holds the result through `var`, or uses it directly in an expression:
  - **Casts are unchanged in effect.** `(sbyte)`, `(byte)`, `(short)`, `(ushort)`, `(int)`, `(uint)`, `(long)`, `(ulong)`, `(nint)`, `(nuint)`, `(char)`, `(Int128)`, `(UInt128)` and `(decimal)` give the value or throw `OverflowException` when it does not fit, in checked and unchecked code alike, exactly as they did on `BigInteger`; `(double)` gives the nearest value and `(float)` the nearest value or infinity. Each was run against the `BigInteger` cast on boundary and random values. `(Half)` does not compile on `Int256`.
  - **Arithmetic wraps** at the ends of the range instead of growing, and throws `OverflowException` in a `checked` context.
  - **`/` and `%` throw `OverflowException` for -2^255 divided by -1**, where `BigInteger` returned 2^255 and 0. Use `Int256.Divide` and `Int256.Mod` for the EVM result.
  - **`.ToBytes()` is always 32 bytes** of two's complement, where `BigInteger.ToBytes()` was the minimal length.
  - **`.AsHex()` is the full word**: `0x` and 64 digits, where `BigInteger.AsHex()` printed the magnitude with no leading zeros and no sign.
  - **`ToString()` is decimal as before, but invariant**: with no provider it no longer follows the current culture's minus sign.
  - **`<<` and `>>` mask the count to 0..255**, where `BigInteger` shifted by any count and never dropped bits on the left.
  - A `ulong` or `UInt256` no longer mixes with the result in arithmetic or comparison; convert it first.
  - `BigInteger.ToInt256Bytes`, `TryWriteInt256Bytes` and `AsInt256Hex` are unchanged in what they return; they now go through `Int256`.
- Every explicit cast out of `UInt256` checks the value in checked and unchecked code alike and throws `OverflowException` when it does not fit, as casts out of `BigInteger` do.
  - `(ulong)` and `(UInt128)` **no longer truncate** in unchecked code. Use `ToUInt64()` or `ToUInt128()` to keep the low bits.
  - `(uint)`, `(ushort)`, `(byte)`, `(char)` and `(nuint)` no longer truncate in unchecked code: `(byte)` of 300 was 44 and now throws.
  - `(double)`, `(float)` and `(decimal)` convert the whole value. They used to convert only the low 64 bits in unchecked code: `(double)` of 2^64 + 300 was 300. `(float)` gives infinity beyond its range, and `(decimal)` throws beyond its range.
  - `(sbyte)`, `(short)`, `(int)`, `(long)`, `(nint)` and `(Int128)` now compile, and throw when the value does not fit.
- Casts into `UInt256` from `float`, `double` and `decimal` convert by value, as casts into `BigInteger` do: the fraction is dropped, and NaN, infinity, a negative value or a value of 2^256 or more throws `OverflowException`. They used to compile through `ulong`: `(UInt256)1e30` was 2^64 - 1, and in unchecked code `(UInt256)(-1.9)` and `(UInt256)double.NaN` were 0.
- `UInt256` formats and parses with the invariant culture when no provider is given: `ToString("N0", null)`, string interpolation with a format, `Parse(Text, null)` and `TryParse(Text, null, ...)` used the current culture. `ToString()` itself was already culture-free. An explicit provider is honoured as before.
- `ToUInt256` (on `byte[]`, `ReadOnlySpan<byte>`, `Span<byte>`), `ToUInt256Array`, `HexToUInt256` (on `string`, `ReadOnlySpan<char>`) and `Utf8JsonReader.GetHexUInt256` return `UInt256` instead of `BigInteger`. `UInt256` converts implicitly to `BigInteger`, so a declaration typed as `BigInteger` still compiles. That does not make the change safe: where the result is used through `var`, or directly in an expression, it now behaves as a 256-bit word. Each of the following compiles or fails differently from before:
  - **Arithmetic wraps.** `A.ToUInt256() - B.ToUInt256()` wraps at 2^256 where it used to go negative, and `(A + B) % C` and `(A * B) % C` take the remainder of the wrapped sum or product. Write `UInt256.AddMod` and `UInt256.MulMod`, or convert to `BigInteger` first.
  - **`ToString()` is `0x` hex**, where `BigInteger` printed decimal. Use `ToString("D", ...)` for decimal.
  - **Casts behave as they did on `BigInteger`**: `(ulong)`, `(int)`, `(long)` and the rest give the value or throw `OverflowException`. `TryToInt32`, `TryToInt64` and `TryToUInt64` report instead of throwing; `ToUInt64()` keeps the low 64 bits.
  - **`.ToBytes()` is always 32 bytes**, where `BigInteger.ToBytes()` was the minimal length.
  - `.AsHex()` and `.AsPaddedHex()` still compile and give the same text, through new members on `UInt256`.
  - An `int` or `long` variable no longer mixes with the result in arithmetic or comparison (`Value + Count` does not compile); convert it with `UInt256.FromInt64(Count)`, which rejects a negative value.
- `ToInt32` and `ToInt64` follow one rule on `byte[]`, `ReadOnlySpan<byte>` and `Span<byte>`: an input of exactly the result's width (4 or 8 bytes) or of exactly 32 bytes (an ABI word) is two's complement; any other length is an unsigned value, zero-extended; a value that does not fit throws `OverflowException`. What changes: on an array, `ToInt32` of four bytes `0xffffffff` is -1 (it threw) and of a 32-byte negative word is the value (it threw); `ToInt64` of one byte `0xff` is 255 (it was -1). On a span, `ToInt32` of one byte `0xff` is 255 (it was -1). `HexToInt64("0xff")` and `GetHexInt64` of `"0xff"` are 255 (they were -1). The spans gain `ToInt64`, `ToUInt64` and `ToBool`.
- Those members reject what does not fit a word: more than 32 bytes or more than 64 hex digits throws `ArgumentException`. Use the new `ToBigInteger` for longer unsigned values.
- `ToUInt256Array` throws `ArgumentException` when the length is not a multiple of 32 bytes. It used to drop a trailing partial word silently.
- `TakeWord(Index)` takes a **word index**, as `SkipWord(Count)` takes a word count: `TakeWord(1)` is bytes 32 to 63. It used to take a byte offset, so `TakeWord(1)` was bytes 1 to 32. A caller that passed a byte offset must divide it by 32, or use `Skip(Offset).TakeWord()`. `TakeWord()` with no argument is unchanged. This still compiles and reads from a different place.
- `ToInt256`, `HexToInt256` and `GetHexInt256` read the input as a 256-bit two's complement word: the sign is bit 255, and shorter input is zero-extended. One byte `0xff` is 255; it was -1. More than 32 bytes throws `ArgumentException`. Results for 32-byte input are unchanged. A negative value written by `BigInteger.ToBytes()` at less than 32 bytes no longer reads back negative (-1 is the byte `0xff`, which now reads as 255): write a signed value with the new `ToInt256Bytes` instead.
- `GetHexUInt256` and `GetHexInt256` require a string or property-name token and the `0x` or `0X` prefix, and throw `JsonException` for anything malformed (wrong token, missing prefix, bad digit, more than 64 digits), with the specific exception inside. They used to take any token, drop its first two characters, and throw `FormatException`, `ArgumentOutOfRangeException` or `IndexOutOfRangeException`. A caller that caught those types must catch `JsonException`.
- Every other reader extension (`GetHexBytes`, `GetHexBigDecimal`, `GetHexUInt64`, `GetHexInt64`, `GetHexUInt32`, `GetHexInt32`) and the `HexBigIntegerJsonConverter` and `HexByteArrayJsonConverter` converters throw `JsonException` where they threw `FormatException`, `OverflowException`, `ArgumentOutOfRangeException` or `IndexOutOfRangeException`; the original is the inner exception. Code that catches `OverflowException` or `FormatException` around deserialization must catch `JsonException` and may inspect `InnerException`. What these members accept is unchanged.
- `BigInteger.AsHex` writes zero as `0x0`, and as `0` without the prefix. It used to write an empty digit string: `0x`, and the empty string without the prefix.
- `HexToUInt256` requires its first two characters to be `0x`, `0X` or `00` (the form `HexToBytes` leaves behind) and throws `FormatException` otherwise, or on a character that is not a hex digit. It used to drop the first two characters unseen, so `"1234"` read as `0x34`. It no longer goes through `HexToBytes`.

### Added
- `Int256`: a signed 256-bit two's complement integer, the EVM word as the signed opcodes and the ABI type `int256` read it. A `readonly struct` over one `UInt256`: the same four limbs, no limb arithmetic of its own, no allocation.
  - Implements `IBinaryInteger<Int256>`, `ISignedNumber<Int256>` and `IMinMaxValue<Int256>`. Operators keep their .NET meaning: `+`, `-`, `*` wrap and throw `OverflowException` in a `checked` context; `/` and `%` truncate toward zero, throw on a zero divisor, and throw `OverflowException` for `MinValue / -1` as `Int128` does; comparisons are signed; `>>` is arithmetic and `>>>` logical.
  - EVM semantics as named methods: `Add`, `Subtract`, `Multiply` and `Negate` wrap in every context, and `Divide` and `Mod` are `SDIV` and `SMOD` (zero divisor gives zero, `MinValue / -1` gives `MinValue`). These six never throw. `Abs` throws `OverflowException` for `MinValue`. There are no named shifts: the EVM shifts are `UInt256.ShiftLeft` and `UInt256.ShiftRightArithmetic` on `AsUnsigned()`, then `AsSigned()`.
  - Conversions: implicit from `long` and `Int128`; implicit to `BigInteger`. Every explicit conversion out of the type (to `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `nint`, `nuint`, `Int128`, `UInt128`, `decimal`, `UInt256`) and in from `UInt256`, `BigInteger`, `float`, `double` or `decimal` checks the value in any context and throws `OverflowException` when it does not fit; a cast in from a fractional value drops the fraction, and a cast out to `float` or `double` gives the nearest value (infinity for a `float` beyond its range). `UInt256.AsSigned()` and `Int256.AsUnsigned()` reinterpret the bits, and `ToInt32()`, `ToInt64()` and `ToInt128()` keep the low bits.
  - Bytes are always 32 bytes of two's complement. `new Int256(ReadOnlySpan<byte>)` zero-extends shorter input, so one byte `0xff` is 255.
  - `ToString()` is decimal with a leading minus; `AsHex()` is the full 64-digit word; `Parse` and `TryParse` read decimal, or a `0x` word zero-extended when short. With no provider, formatting and parsing use the invariant culture.
- `HexInt256JsonConverter`: reads and writes `Int256` as the full `0x` two's complement word. Every malformed value is a `JsonException`.
- `UInt256.AsSigned()`.
- `Int256Benchmarks`: `Int256` against `BigInteger` for add, multiply, divide and compare.
- `docs/decisions/0003-int256.md`.
- `BigInteger.ToInt256Bytes`, `TryWriteInt256Bytes` and `AsInt256Hex`: a signed value as exactly 32 bytes (or 64 hex digits) of two's complement, the write side of `ToInt256`. The pair round-trips every value from -2^255 to 2^255 - 1; a value outside that range throws `OverflowException`. `ToBytes`, `TryWriteBytes` and `AsPaddedHex` are unchanged.
- `ToBigInteger` on `byte[]`, `ReadOnlySpan<byte>` and `Span<byte>`: an unsigned integer of any length. The `BigDecimal` helpers and `HexBigIntegerJsonConverter` use it and stay unbounded.
- `UInt256.MulDiv` and `UInt256.MulDivRoundingUp`: `Left * Right / Denominator` on the full 512-bit product. They throw `DivideByZeroException` on a zero denominator and `OverflowException` when the quotient does not fit.
- `HexUInt256JsonConverter`: reads and writes `UInt256` as a JSON-RPC quantity. Every malformed or out-of-range value is a `JsonException`.
- On `UInt256`: `AsHex` and `AsPaddedHex` (the same text as the `BigInteger` extensions); `FromInt64`, which rejects a negative value; `TryToInt32`, `TryToInt64` and `TryToUInt64`, which report a value that does not fit; `IsSignBitSet` and `ToSignedBigInteger`, the 256-bit two's complement reading.
- `docs/decisions/0002-uint256-helpers.md`.
- `UInt256`: a `readonly struct` of four `ulong` limbs for the Ethereum Virtual Machine word. No arithmetic member allocates.
  - Implements `IBinaryInteger<UInt256>`, `IUnsignedNumber<UInt256>` and `IMinMaxValue<UInt256>`. Operators keep their .NET meaning: `+`, `-`, `*` wrap modulo 2^256 and throw `OverflowException` in a `checked` context, `/` and `%` throw on a zero divisor, shift operators use the count modulo 256.
  - EVM opcode semantics as named methods: `Add`, `Subtract`, `Multiply`, `Divide` and `Mod` (zero divisor gives zero), `SignedDivide`, `SignedMod`, `AddMod`, `MulMod` (full-width intermediate), `Exp`, `SignExtend` (`int` index first), `ShiftLeft`, `ShiftRight`, `ShiftRightArithmetic` (`int` shift first, saturating at 256), `And`, `Or`, `Xor`, `Not`, `GetByte`, `SignedLessThan`, `SignedGreaterThan`, `IsZero`.
  - Conversions: big-endian bytes (`new UInt256(ReadOnlySpan<byte>)`, `ToBytes`, `TryWriteBytes`), `ulong`, `UInt128`, `BigInteger`; `ToInt32Saturating` for counts popped from the stack; `ToString` gives `0x`-prefixed lowercase hex; `Parse` / `TryParse` read decimal, and hex when the text starts with `0x`; explicit casts to the built-in numeric types check the value in every context (see the breaking notes above).
- Tests for `UInt256`: edge values for every operation, hand-computed EVM cases, and seeded random comparison against `BigInteger`.
- `UInt256Benchmarks`: `UInt256` against `BigInteger` for add, multiply, divide, mulmod, exp, shifts and byte conversion.
- `docs/decisions/0001-uint256.md`.

### Changed
- Targets `net11.0`; `global.json` pins SDK 11.0.100.
- `Microsoft.SourceLink.GitHub` moves to 11.0.101: 10.0.300 brought in a `Microsoft.Build.Tasks.Git` with a known moderate advisory (GHSA-23fw-v26w-5fgq), which fails the build with warnings as errors.
- The Boyer-Moore table builders take `ReadOnlySpan<byte>` patterns (CA1517 under the .NET 11 analyzers). The public methods are unchanged.

## [1.0.0] - 2026-05-20

### Added
- Initial public release. Targets `net10.0`.
- Extension methods for `BigInteger` — `ToBigDecimal`, `ToBytes`, `TryWriteBytes`, `AsHex`, `AsPaddedHex`.
- Extension methods for `byte[]`, `ReadOnlySpan<byte>`, `Span<byte>` — span/memory projections, `uint256`/`int256` decoding (single + array), fixed-width integer conversions, `0x`-prefixed hex and Base64 formatting, fixed-width `AsPaddedHex`, Brotli compression (sync + async).
- Boyer-Moore byte-pattern search: `BoyerMooreSearch` (all occurrences) and `BoyerMooreIndexOf` (first match, `IndexOf`-style).
- `0x`-prefixed hexadecimal parsing extensions for `string` and `ReadOnlySpan<char>`.
- `Utf8JsonReader` hex extensions: `GetHexBytes`, `GetHexUInt256` / `GetHexInt256`, `GetHexUInt64` / `GetHexInt64`, `GetHexUInt32` / `GetHexInt32`, `GetHexBigDecimal`, `GetStringOptimized` (pooled via `StringPool.Shared`).
- `ClientWebSocket` JSON helpers — `SendJsonAsync` / `ReceiveJsonAsync`.
- `AsyncExtensions.RunSync` — deadlock-safe sync-over-async on `TaskScheduler.Default`.
- Generic `Take` / `Skip` (and bounds-safe `SafeTake` / `SafeSkip`) for `Span<T>` and `ReadOnlySpan<T>`.
- `HexBigIntegerJsonConverter` and `HexByteArrayJsonConverter` for `System.Text.Json` — `0x`-prefixed lowercase hex round-trip.
- `TryWriteBytes(Span<byte>)` overloads on `int`, `uint`, `long`, `ulong`, `BigInteger`, `bool` for zero-allocation serialization.
- `ToBytes` on `uint` and `ulong`.
- Test suite covering hex round-trips, endianness, padded hex, Brotli round-trip, Boyer-Moore correctness, and JSON converter round-trips.
- BenchmarkDotNet project for hex parsing, Boyer-Moore vs span `IndexOf`, and Brotli compression.

[Unreleased]: https://github.com/Texnomic/Types.Extensions/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/Texnomic/Types.Extensions/releases/tag/v1.0.0
