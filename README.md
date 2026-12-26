# Texnomic.Types.Extensions

[![NuGet](https://img.shields.io/nuget/v/Texnomic.Types.Extensions.svg)](https://www.nuget.org/packages/Texnomic.Types.Extensions/)
[![Downloads](https://img.shields.io/nuget/dt/Texnomic.Types.Extensions.svg)](https://www.nuget.org/packages/Texnomic.Types.Extensions/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-512BD4.svg)](https://dotnet.microsoft.com/)

A focused collection of high-performance extension methods for common .NET 11 types, with first-class support for **Ethereum-style 256-bit word encoding**, **hexadecimal parsing**, **Brotli compression**, and **JSON converters** for `BigInteger` and `byte[]`. It also ships **`UInt256`**, an allocation-free 256-bit integer with Ethereum Virtual Machine arithmetic.

Targets `net11.0` and uses C# 14 *extension blocks* for ergonomic call sites such as `Bytes.ToUInt256()` and `"0xabc".HexToInt64()`.

## Installation

```sh
dotnet add package Texnomic.Types.Extensions
```

## Usage

### Hex parsing

```csharp
using Texnomic.Types.Extensions;

byte[]     Bytes = "0xdeadbeef".HexToBytes();
int        I32   = "0x1a".HexToInt32();          // 26
UInt256    U256  = "0xff...ff".HexToUInt256();   // 2^256 - 1
```

### Ethereum ABI 256-bit word decoding

```csharp
ReadOnlySpan<byte> Payload = ...;                // ABI-encoded return data

UInt256[] Words  = Payload.ToUInt256Array();     // one word per 32 bytes
UInt256   First  = Payload.TakeWord().ToUInt256();
UInt256   Second = Payload.TakeWord(1).ToUInt256();   // word index, not byte offset
BigInteger Wide  = Payload.ToBigInteger();        // unsigned, any length
```

### `UInt256`: the EVM word

```csharp
UInt256 Balance = UInt256.Parse("1000000000000000000", CultureInfo.InvariantCulture);  // 1 ether in wei
UInt256 Word    = new UInt256(Payload.TakeWord());                                     // up to 32 big-endian bytes

UInt256 Sum      = Balance + Word;                        // wraps modulo 2^256
UInt256 Quotient = UInt256.Divide(Balance, UInt256.Zero); // 0, the EVM DIV rule
UInt256 Product  = UInt256.MulMod(Balance, Word, Prime);  // full 512-bit product, then reduced
UInt256 Signed   = UInt256.SignedDivide(Balance, Word);   // SDIV, two's complement

byte[] Bytes = Sum.ToBytes();                             // exactly 32 big-endian bytes
string Hex   = Sum.ToString();                            // "0x..." with no leading zeros
```

`UInt256` is a `readonly struct` of four `ulong` limbs. It implements the `System.Numerics` generic math interfaces (`IBinaryInteger<UInt256>`, `IUnsignedNumber<UInt256>`, `IMinMaxValue<UInt256>`), so it works in generic numeric code, and none of its arithmetic allocates.

Operators and named methods differ on purpose in four places:

| | Operator (the .NET rule) | Named method (the EVM rule) |
|---|---|---|
| Overflow | `+`, `-`, `*` wrap, and throw `OverflowException` inside `checked` | `Add`, `Subtract`, `Multiply` always wrap |
| Division by zero | `/` and `%` throw `DivideByZeroException` | `Divide` and `Mod` return zero |
| Shift by 256 or more | `<<` and `>>` use the count modulo 256 | `ShiftLeft`, `ShiftRight` return zero; `ShiftRightArithmetic` returns zero or all ones |
| Signed and modular opcodes | none | `SignedDivide`, `SignedMod`, `AddMod`, `MulMod`, `Exp`, `SignExtend`, `SignedLessThan`, `SignedGreaterThan`, `GetByte` |

The named methods take their arguments in EVM stack order, top first: `ShiftLeft(Shift, Value)`, `SignExtend(ByteIndex, Value)`. The shift count and byte index are `int`, so a call with its arguments swapped does not compile. A count popped from the stack as a word goes through `ToInt32Saturating()`, which keeps a huge count huge: `UInt256.ShiftLeft(Popped.ToInt32Saturating(), Value)`.

The `ToUInt256`, `ToUInt256Array`, `HexToUInt256` and `GetHexUInt256` extension methods return `UInt256`; the signed ones (`ToInt256`, `HexToInt256`, `GetHexInt256`) return `Int256`, the same word read as two's complement. `UInt256.MulDiv` and `MulDivRoundingUp` give `Left * Right / Denominator` on the full 512-bit product, and `HexUInt256JsonConverter` reads and writes JSON-RPC quantities.

**Porting from `BigInteger`.** Arithmetic on a `UInt256` wraps at 2^256. `(A + B) % C` and `(A * B) % C` therefore take the remainder of a wrapped value and are silently wrong where the sum or product overflows; write `UInt256.AddMod(A, B, C)` and `UInt256.MulMod(A, B, C)`. For narrowing, pick by what "too large" means: `ToInt32Saturating()` for a shift count or byte index, where a huge value has a defined result; `TryToInt32(out ...)` for a memory offset, a length or a jump destination, where it is an error. `IsSignBitSet` and `ToSignedBigInteger()` show a word as the signed opcodes see it.

**Signed words.** `ToInt256` reads 32 bytes of two's complement, and `BigInteger.ToInt256Bytes()` writes them; the pair round-trips every value from -2^255 to 2^255 - 1. Do not write a signed value with `ToBytes()`: it emits the shortest form, in which -1 and 255 are the same byte `0xff`.

See [docs/decisions/0001-uint256.md](docs/decisions/0001-uint256.md) and [docs/decisions/0002-uint256-helpers.md](docs/decisions/0002-uint256-helpers.md) for the design records.

### `Int256`: the signed word

`Int256` is the same 256 bits read as two's complement: the range -2^255 to 2^255 - 1, as the signed opcodes and the ABI type `int256` read a word. It is a `readonly struct` over one `UInt256`, so it has the same four limbs and none of its arithmetic allocates.

```csharp
Int256 Balance = -5;                                  // int, long and Int128 widen implicitly
Int256 Delta = Int256.Parse("-1000000000000000000", CultureInfo.InvariantCulture);

var Sum = Balance + Delta;                            // wraps; throws OverflowException when checked
var Quotient = Int256.Divide(Sum, Int256.Zero);       // EVM SDIV: zero, never throws
var IsLess = Sum < Int256.Zero;                       // signed comparison, EVM SLT

UInt256 Word = Sum.AsUnsigned();                      // the same bits, unsigned
Int256 Back = Word.AsSigned();

string Decimal = Sum.ToString("D", null);             // "-1000000000000000005"
string Hex = Sum.ToString();                          // 0x and 64 digits of two's complement; AsHex() is the same
```

Operators keep their .NET meaning, as on `long` and `Int128`: `+`, `-`, `*` wrap and throw `OverflowException` in a `checked` context; `/` and `%` truncate toward zero, throw on a zero divisor and on `MinValue / -1`; `>>` is arithmetic and `>>>` is logical, with the count masked to 0..255. `Add`, `Subtract`, `Multiply` and `Negate` wrap in every context, and `Divide` and `Mod` are the EVM `SDIV` and `SMOD`; these six never throw. `Abs` throws for `MinValue`.

Everything else the EVM defines on a word is on `UInt256`, including the shifts whose count saturates. There are no named shifts on `Int256`, because an `int` converts to it and a `(count, value)` method would accept the two in either order:

```csharp
var Sar = UInt256.ShiftRightArithmetic(Count, Value.AsUnsigned()).AsSigned();   // EVM SAR: -1 for a negative value and a count of 256 or more
```

The two types do not mix: `Signed + Unsigned` does not compile. Every explicit cast out of `Int256` (to `UInt256`, to `long`, `int`, `ulong`, `decimal` and the rest) checks the value in any context and throws `OverflowException` when it does not fit, as casts from `BigInteger` do. `AsUnsigned()` and `AsSigned()` reinterpret the bits; `ToInt32()`, `ToInt64()` and `ToInt128()` keep the low bits. `UInt256` follows the same rule: its casts check the value, and `ToUInt64()` and `ToUInt128()` keep the low bits. A cast in from `double`, `float` or `decimal`, to either type, drops the fraction and throws for NaN, infinity or a value out of range.

Text is formatted and parsed with the invariant culture unless a provider is passed; this now holds for `UInt256` too. `ToString()` is the two's complement word, `0x` and 64 hex digits, as `UInt256.ToString()` is `0x` hex; `ToString("D", null)` is decimal with a leading minus. `Parse` takes decimal, or a `0x` word of up to 64 digits, zero-extended when short. `HexInt256JsonConverter` reads and writes the full `0x` word. See [`docs/decisions/0003-int256.md`](docs/decisions/0003-int256.md).

### Fixed-width hex (preserves leading zeros)

```csharp
BigInteger Address = ...;
string Hex = Address.AsPaddedHex(Width: 20);     // 40-char hex, "0x000...000abc"

byte[] Hash = ...;
string Bytes32 = Hash.AsPaddedHex(Width: 32);    // 64-char hex
```

### JSON converters for `BigInteger` and `byte[]`

```csharp
using Texnomic.Types.Extensions.Json;
using System.Text.Json;

var Options = new JsonSerializerOptions
{
    Converters =
    {
        new HexUInt256JsonConverter(),
        new HexInt256JsonConverter(),
        new HexBigIntegerJsonConverter(),
        new HexByteArrayJsonConverter(),
    },
};

// Round-trips "0x..." strings as UInt256 / BigInteger / byte[] transparently.
var Block = JsonSerializer.Deserialize<EvmBlock>(Json, Options);
```

Both converters read and write `0x`-prefixed lowercase hexadecimal — the canonical Ethereum JSON-RPC `data` / `quantity` format.

### Zero-allocation writes via `TryWriteBytes`

```csharp
Span<byte> Buffer = stackalloc byte[32];

if (Value.TryWriteBytes(Buffer, out var Written, IsBigEndian: true))
{
    // 'Written' bytes of the encoded payload are now in Buffer.
}
```

Available on `int`, `uint`, `long`, `ulong`, `BigInteger`, and `bool`.

### Brotli compression

```csharp
byte[] Compressed   = Payload.Compress();
byte[] Decompressed = Compressed.Decompress();

// Async equivalents
byte[] Zipped       = await Payload.CompressAsync();
byte[] Unzipped     = await Zipped.DecompressAsync();
```

### Boyer-Moore byte search

```csharp
ReadOnlySpan<byte> Data    = ...;
ReadOnlySpan<byte> Pattern = ...;

int Offset = Data.BoyerMooreIndexOf(Pattern);    // -1 if no match (IndexOf-style)
List<int> All = Data.BoyerMooreSearch(Pattern);  // every occurrence
```

### Sync-over-async, deadlock-safe

```csharp
Func<Task<int>> Work = async () => await ComputeAsync();
int Result = Work.RunSync();   // runs on TaskScheduler.Default, no captured context
```

### JSON over WebSocket

```csharp
await Socket.SendJsonAsync(Request, JsonOptions, CancellationToken);

Memory<byte> Buffer = new byte[64 * 1024];
var Response = await Socket.ReceiveJsonAsync<MyResponse>(Buffer, JsonOptions, CancellationToken);
```

### Pooled JSON string reads

```csharp
public static MyDto Read(ref Utf8JsonReader Reader)
{
    var Symbol = Reader.GetStringOptimized();    // interned via StringPool.Shared
    var Value  = Reader.GetHexUInt256();         // "0x..." → UInt256
    return new MyDto(Symbol, Value);
}
```

## Module overview

| Source file | Target type | Highlights |
|---|---|---|
| [`AsyncExtensions.cs`](Source/Texnomic.Types.Extensions/AsyncExtensions.cs) | `Func<Task>`, `Func<Task<T>>`, `Task<T>` | `RunSync()` |
| [`BigIntegerExtensions.cs`](Source/Texnomic.Types.Extensions/BigIntegerExtensions.cs) | `BigInteger` | `ToBigDecimal`, `ToBytes`, `TryWriteBytes`, `AsHex`, `AsPaddedHex` |
| [`BoolExtensions.cs`](Source/Texnomic.Types.Extensions/BoolExtensions.cs) | `bool` | `ToBytes`, `TryWriteBytes`, `AsHex` |
| [`ByteArrayExtensions.cs`](Source/Texnomic.Types.Extensions/ByteArrayExtensions.cs) | `byte[]` | Span/memory projections, 256-bit decoding, hex / `AsPaddedHex` / Base64, Brotli compression (sync + async) |
| [`ByteReadOnlySpanExtensions.cs`](Source/Texnomic.Types.Extensions/ByteReadOnlySpanExtensions.cs) | `ReadOnlySpan<byte>` | + `TakeWord` / `SkipWord` + `BoyerMooreSearch` / `BoyerMooreIndexOf` |
| [`ByteSpanExtensions.cs`](Source/Texnomic.Types.Extensions/ByteSpanExtensions.cs) | `Span<byte>` | Writable-span variant |
| [`ClientWebSocketExtensions.cs`](Source/Texnomic.Types.Extensions/ClientWebSocketExtensions.cs) | `ClientWebSocket` | `SendJsonAsync` / `ReceiveJsonAsync` |
| [`DecimalExtensions.cs`](Source/Texnomic.Types.Extensions/DecimalExtensions.cs) | `decimal` | `AsHex` |
| [`IntegerExtensions.cs`](Source/Texnomic.Types.Extensions/IntegerExtensions.cs) | `int`, `uint` | `ToBytes`, `TryWriteBytes`, `AsHex` |
| [`LongExtensions.cs`](Source/Texnomic.Types.Extensions/LongExtensions.cs) | `long`, `ulong` | `ToBytes`, `TryWriteBytes`, `AsHex` |
| [`ReadOnlySpanExtensions.cs`](Source/Texnomic.Types.Extensions/ReadOnlySpanExtensions.cs) | `ReadOnlySpan<T>` | `Take` / `Skip` + bounds-safe `SafeTake` / `SafeSkip` |
| [`SpanExtensions.cs`](Source/Texnomic.Types.Extensions/SpanExtensions.cs) | `Span<T>` | `Take` / `Skip` |
| [`UInt256.cs`](Source/Texnomic.Types.Extensions/UInt256.cs) and `UInt256.*.cs` | `UInt256` (new type) | 256-bit EVM word: wrapping arithmetic, `Divide` / `Mod` / `SignedDivide` / `SignedMod`, `AddMod` / `MulMod` / `Exp`, `SignExtend`, shifts, bitwise, signed and unsigned comparison, 32-byte big-endian conversion, generic math |
| [`Int256.cs`](Source/Texnomic.Types.Extensions/Int256.cs) and `Int256.*.cs` | `Int256` (new type) | Signed 256-bit word over one `UInt256`: .NET operators, EVM `Divide` / `Mod` / shifts as named methods, generic math, decimal text, 32-byte two's complement |
| [`StringExtensions.cs`](Source/Texnomic.Types.Extensions/StringExtensions.cs) | `string` | `RemoveHexPrefix`, hex parsing to bytes / `BigDecimal` / 32/64/256-bit ints |
| [`StringReadOnlySpanExtensions.cs`](Source/Texnomic.Types.Extensions/StringReadOnlySpanExtensions.cs) | `ReadOnlySpan<char>` | Zero-allocation hex parsing |
| [`Utf8JsonReaderExtensions.cs`](Source/Texnomic.Types.Extensions/Utf8JsonReaderExtensions.cs) | `Utf8JsonReader` | Hex-token decoders, `GetStringOptimized` (`StringPool.Shared`) |
| [`Json/HexBigIntegerJsonConverter.cs`](Source/Texnomic.Types.Extensions/Json/HexBigIntegerJsonConverter.cs) | `BigInteger` | `JsonConverter<BigInteger>` — `0x`-prefixed lowercase hex |
| [`Json/HexUInt256JsonConverter.cs`](Source/Texnomic.Types.Extensions/Json/HexUInt256JsonConverter.cs) | `UInt256` | `JsonConverter<UInt256>` — JSON-RPC quantity (`0x`, lowercase, no leading zeros) |
| [`Json/HexInt256JsonConverter.cs`](Source/Texnomic.Types.Extensions/Json/HexInt256JsonConverter.cs) | `Int256` | `JsonConverter<Int256>` — the full `0x` two's complement word, 64 digits |
| [`Json/HexByteArrayJsonConverter.cs`](Source/Texnomic.Types.Extensions/Json/HexByteArrayJsonConverter.cs) | `byte[]` | `JsonConverter<byte[]>` — `0x`-prefixed lowercase hex |

## Dependencies

| Package | Purpose |
|---|---|
| [`CommunityToolkit.HighPerformance`](https://www.nuget.org/packages/CommunityToolkit.HighPerformance) | `StringPool` for allocation-free repeated string reads. |
| [`ExtendedNumerics.BigDecimal`](https://www.nuget.org/packages/ExtendedNumerics.BigDecimal) | Arbitrary-precision decimal arithmetic used by `ToBigDecimal` / `HexToBigDecimal`. |
| [`Throw`](https://www.nuget.org/packages/Throw) | Fluent argument validation. |

## Building from source

```sh
git clone https://github.com/Texnomic/Types.Extensions
cd Types.Extensions
dotnet build
dotnet test
dotnet pack -c Release
```

Run benchmarks:

```sh
dotnet run --project Benchmarks/Texnomic.Types.Extensions.Benchmarks -c Release -- --filter '*'
```

## License

[MIT](LICENSE) © Texnomic.
