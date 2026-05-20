# Changelog

All notable changes to this project are documented in this file. The format
follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this
project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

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
