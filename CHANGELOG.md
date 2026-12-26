# Changelog

All notable changes to this project are documented in this file. The format
follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this
project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

The next version is intended to be **2.0.0**, because of the breaking changes below. The version property itself has not been changed yet.

### Breaking
- `ToUInt256` (on `byte[]`, `ReadOnlySpan<byte>`, `Span<byte>`), `ToUInt256Array`, `HexToUInt256` (on `string`, `ReadOnlySpan<char>`) and `Utf8JsonReader.GetHexUInt256` return `UInt256` instead of `BigInteger`. `UInt256` converts implicitly to `BigInteger`, so a caller typed as `BigInteger` still compiles; a caller using `var` now gets wrapping 256-bit arithmetic.
- Those members reject what does not fit a word: more than 32 bytes or more than 64 hex digits throws `ArgumentException`. Use the new `ToBigInteger` for longer unsigned values.
- `ToUInt256Array` throws `ArgumentException` when the length is not a multiple of 32 bytes. It used to drop a trailing partial word silently.
- `TakeWord(Index)` takes a **word index**, as `SkipWord(Count)` takes a word count: `TakeWord(1)` is bytes 32 to 63. It used to take a byte offset, so `TakeWord(1)` was bytes 1 to 32. A caller that passed a byte offset must divide it by 32, or use `Skip(Offset).TakeWord()`. `TakeWord()` with no argument is unchanged.
- `BigInteger.AsHex` writes zero as `0x0` (or `0` without the prefix). It used to write an empty digit string, `0x`.
- `HexToUInt256` and `GetHexUInt256` throw `FormatException` on a character that is not a hex digit, and no longer go through `HexToBytes`.

### Added
- `ToBigInteger` on `byte[]`, `ReadOnlySpan<byte>` and `Span<byte>`: an unsigned integer of any length. The `BigDecimal` helpers and `HexBigIntegerJsonConverter` use it and stay unbounded.
- `UInt256.MulDiv` and `UInt256.MulDivRoundingUp`: `Left * Right / Denominator` on the full 512-bit product. They throw `DivideByZeroException` on a zero denominator and `OverflowException` when the quotient does not fit.
- `HexUInt256JsonConverter`: reads and writes `UInt256` as a JSON-RPC quantity.
- `docs/decisions/0002-uint256-helpers.md`.
- `UInt256`: a `readonly struct` of four `ulong` limbs for the Ethereum Virtual Machine word. No arithmetic member allocates.
  - Implements `IBinaryInteger<UInt256>`, `IUnsignedNumber<UInt256>` and `IMinMaxValue<UInt256>`. Operators keep their .NET meaning: `+`, `-`, `*` wrap modulo 2^256 and throw `OverflowException` in a `checked` context, `/` and `%` throw on a zero divisor, shift operators use the count modulo 256.
  - EVM opcode semantics as named methods: `Add`, `Subtract`, `Multiply`, `Divide` and `Mod` (zero divisor gives zero), `SignedDivide`, `SignedMod`, `AddMod`, `MulMod` (full-width intermediate), `Exp`, `SignExtend` (`int` index first), `ShiftLeft`, `ShiftRight`, `ShiftRightArithmetic` (`int` shift first, saturating at 256), `And`, `Or`, `Xor`, `Not`, `GetByte`, `SignedLessThan`, `SignedGreaterThan`, `IsZero`.
  - Conversions: big-endian bytes (`new UInt256(ReadOnlySpan<byte>)`, `ToBytes`, `TryWriteBytes`), `ulong`, `UInt128`, `BigInteger`; `ToInt32Saturating` for counts popped from the stack; `ToString` gives `0x`-prefixed lowercase hex; `Parse` / `TryParse` read decimal, and hex when the text starts with `0x`; narrowing casts to `ulong` and `UInt128` truncate, or throw in a `checked` context.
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
