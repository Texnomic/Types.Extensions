# 0002: Word decoding returns `UInt256`

- Status: accepted
- Date: 2026-12-26

## Context

[0001](0001-uint256.md) added `UInt256`. The helpers that decode bytes and hex into 256-bit words still returned `System.Numerics.BigInteger`, under names that now clash with the type (`ToUInt256`, `HexToUInt256`, `GetHexUInt256`). The maintainer approved replacing the `BigInteger`-based word handling with `UInt256` on 2026-12-26.

## Decisions

### Return type (ruling, maintainer, 2026-12-26)

`ToUInt256` on `byte[]`, `ReadOnlySpan<byte>` and `Span<byte>`, `ToUInt256Array`, `HexToUInt256` on `string` and `ReadOnlySpan<char>`, and `Utf8JsonReader.GetHexUInt256` return `UInt256`. This is a breaking change, intended for version 2.0.0. The version property lives in `Directory.Build.props` and has not been changed here.

`UInt256` converts implicitly to `BigInteger`, so `BigInteger X = Bytes.ToUInt256();` still compiles. That softens the change; it does not make it safe. Wherever the result is used through `var` or directly in an expression, it is now a 256-bit word:

| Before, on `BigInteger` | Now, on `UInt256` | What a consumer does |
|---|---|---|
| `A - B` goes negative; sums and products grow | Wraps at 2^256 | Decide whether wrapping is meant; convert to `BigInteger` where it is not |
| `(A + B) % C`, `(A * B) % C` are exact | The remainder of the wrapped sum or product: silently wrong on overflow | `UInt256.AddMod`, `UInt256.MulMod` |
| `ToString()` prints decimal | Prints `0x` hex | `ToString("D", Provider)` for decimal |
| `(ulong)Value` throws when it does not fit | Keeps the low 64 bits in unchecked code | `checked((ulong)Value)`, or `TryToUInt64` |
| `(int)Value`, `(long)Value` throw when they do not fit | Do not compile | `TryToInt32`, `TryToInt64`, or `ToInt32Saturating` for counts |
| `.ToBytes()` is the minimal length | Always 32 bytes | Nothing if a word is wanted; trim if not |
| `.AsHex()`, `.AsPaddedHex()` | Still compile, same text, through members on `UInt256` | Nothing |
| `Value + Count` with an `int` or `long` variable | Does not compile | `(UInt256)Count`, which rejects a negative value |

The first two rows compile without a warning and are the ones to search for when porting.

The signed members (`ToInt256`, `HexToInt256`, `GetHexInt256`) stay `BigInteger`. There is no `Int256` type. Their reading of the bytes changed; see "Signed 256-bit decoding" below.

### Input that does not fit a word

`BigInteger` accepted any length. A word cannot, so the word decoders throw:

| Input | Behaviour |
|---|---|
| Fewer than 32 bytes, or fewer than 64 hex digits | Zero-extended. Empty input is zero |
| More than 32 bytes | `ArgumentException`, in either byte order, even if the extra bytes are zero |
| More than 64 hex digits | `ArgumentException`, leading zeros included |
| A character that is not a hex digit | `FormatException` |
| `ToUInt256Array` on a length that is not a multiple of 32 | `ArgumentException`. It used to drop the trailing partial word without a sign |

Length is checked, not value, so that a caller cannot pass a 40-byte buffer and get an answer that depends on its contents.

For unsigned values of any length there is now `ToBigInteger` on the same three receivers. The `BigDecimal` helpers (`HexToBigDecimal`, `GetHexBigDecimal`) and `HexBigIntegerJsonConverter` use it, so they are as unbounded as before.

### `HexToUInt256` reads digits directly and does not check the prefix

`HexToUInt256` on `string` and `ReadOnlySpan<char>` skips the two prefix characters without looking at them, as every hex member of this library always has, and reads the digits straight into the four limbs. It allocates nothing and does not modify its input. Text shorter than two characters, or a character that is not a hex digit, is a `FormatException`. A bare prefix with no digits is zero.

Not checking the prefix is deliberate, and follows from the next section: a string that has been through `HexToBytes` may read `00abc` instead of `0xabc`, and has to parse to the same value. A strict check was tried during review and failed for exactly that reason, on a pooled string that another reader had aligned.

### `GetHexUInt256` and the JSON converter are strict, and read UTF-8

`Utf8JsonReader.GetHexUInt256` and `HexUInt256JsonConverter` are where untrusted JSON arrives, so they check what the string members cannot:

- The token must be a JSON string or a property name. A number, `null`, a boolean or a container is rejected.
- The value must start with `0x` or `0X`, followed by at most 64 hex digits in either letter case, leading zeros allowed.
- A bare `0x` is read as zero. JSON-RPC says a quantity has at least one digit; the lenient reading is kept because an empty value was zero before this change and nodes do return bare prefixes for empty data. This is listed under open questions.

They parse the token's UTF-8 bytes directly. No string is created and the shared string pool is not used, so the result cannot depend on a pooled string that `GetHexBytes` has aligned in place.

`GetHexUInt256` throws `InvalidOperationException` for a wrong token, `FormatException` for a missing prefix or a bad digit, and `ArgumentException` for more than 64 digits. The converter turns all three into `JsonException`, with the cause as the inner exception, so a caller that catches `JsonException` around deserialization sees every bad value.

The converter's `Read` and `Write` parameters keep the base class's lower-case names (`reader`, `typeToConvert`, `options`, `writer`, `value`). That is the CA1725 ruling recorded in 0001, which covers overrides; it is not a new exception.

### `HexToBytes` aligns odd-length input in place, on purpose

`HexToBytes` pads an odd-length payload by overwriting the `x` of the `0x` prefix with `0` in the caller's memory, which avoids an allocation; `"0xabc"` becomes `"00abc"`. This is intentional. A change that decoded into a new buffer instead was proposed in a downstream repository in December 2026 and closed unmerged, and the maintainer confirmed on 2026-12-25 and again on 2026-12-26 that the behaviour is deliberate. The reason was not written down.

Do not "fix" it. A test, `HexToBytesAlignsInPlace`, pins it. Nothing in this change alters `HexToBytes`, `GetHexBytes` or anything that calls them.

### `TakeWord` takes a word index

`TakeWord(Index)` returned the 32 bytes starting at byte `Index`, while `SkipWord(Count)` skipped `Count` words. `TakeWord(Index)` now returns word `Index`, bytes `Index * 32` to `Index * 32 + 31`, so that `Data.TakeWord(N)` equals `Data.SkipWord(N).TakeWord()`.

This is a silent behaviour change for any caller that passes a non-zero byte offset: the call still compiles and reads from a different place. Such a caller must pass `Offset / 32`, or write `Skip(Offset).TakeWord()`. `TakeWord()` with no argument is unchanged.

### `BigInteger.AsHex` and zero

`BigInteger.Zero.AsHex()` returned `0x`, an empty digit string. It now returns `0x0` (`0` without the prefix), the JSON-RPC quantity form. `HexBigIntegerJsonConverter` special-cased zero before and still does; its output is identical for every value, which a test checks against `HexUInt256JsonConverter`. A negative value still loses its sign, as before.

### `MulDiv` and `MulDivRoundingUp`

`UInt256.MulDiv(Left, Right, Denominator)` is `floor(Left * Right / Denominator)` on the full 512-bit product, the `mulDiv` of fixed-point contract libraries. `MulDivRoundingUp` is the ceiling.

They are not EVM opcodes, so they do not follow the "zero on a zero divisor" rule of `Divide`, `Mod`, `AddMod` and `MulMod`. They throw, as the Solidity libraries revert: `DivideByZeroException` for a zero denominator, `OverflowException` when the quotient, or the rounded-up quotient, is 2^256 or more. They share the long division of 0001, here with an eight-limb quotient.

### `HexUInt256JsonConverter`

Reads and writes a `UInt256` as a JSON-RPC quantity: `0x`, lowercase, no leading zeros, `0x0` for zero. What it accepts on read is described above.

It supports values only. Property names (dictionary keys) are left out on purpose; see the open questions. `GetHexUInt256` itself does read a property-name token, for callers that walk an object by hand.

### Signed 256-bit decoding (applied; awaiting the maintainer's confirmation)

`ToInt256` on the three byte receivers, `HexToInt256` and `GetHexInt256` now read the input as a 256-bit two's complement word: shorter input is zero-extended, and the sign is bit 255. One byte `0xff` is 255. More than 32 bytes throws `ArgumentException`. Before, the sign was taken at the input's own length, so `0xff` was -1.

This is what the ABI and the EVM mean by a signed word. Every current caller that could be found passes 32 bytes, for which the result is the same under both rules. It is in its own commit so that it can be reverted alone.

The narrow decoders are **not** changed and stay inconsistent; see the open questions.

### Additions to `UInt256` for callers porting from `BigInteger`

- `AsHex(Prefixed)` and `AsPaddedHex(Width, Prefixed)`, with exactly the text the `BigInteger` extensions give for the same value. They exist so that call sites written against a decoded `BigInteger` keep compiling and printing the same.
- Explicit conversions from `int` and `long`, and `FromInt64`, which throw `OverflowException` on a negative value. They are explicit so that they cannot apply silently: `ShiftLeft(Value, 8)` and the other swapped calls of 0001 still fail to compile with CS1503, and an `int` variable still does not convert implicitly (CS0266). `byte`, `ushort` and `uint` already converted implicitly through `ulong`, and no operator was added for them.
- `TryToInt32`, `TryToInt64`, `TryToUInt64`: narrowing that reports failure. Rule of use: a shift count or byte index saturates (`ToInt32Saturating`), because a huge count has a defined result; a memory offset, a length or a jump destination must fail (`TryToInt32`), because there is no meaningful substitute.
- `IsSignBitSet` and `ToSignedBigInteger()`: bit 255, and the word as a signed integer from -2^255 to 2^255 - 1, for display and tracing. The name is not `IsNegative`, because the type is unsigned and a value is negative only under one reading of it.

## Open questions

1. **The narrow decoders are inconsistent, and are left as they are.**
   - `ToInt32` is unsigned on `byte[]` (`0xff` is 255, and 32 bytes of `0xff` throw `OverflowException`) and signed at the input's own length on spans (-1 for both).
   - `ToInt64` on `byte[]` is signed at the input's own length.
   - Callers rely on both forms: some decode offsets and lengths from arrays and need the unsigned reading, others decode words from spans. Tests named "Pinned: ..." hold the current behaviour.
   - Options: (a) make all of them unsigned and add signed variants by name; (b) make all of them 256-bit two's complement like `ToInt256`; (c) leave them.
2. **A bare `0x` is zero** in `HexToUInt256`, `GetHexUInt256` and the converter. Strict JSON-RPC would reject it.
3. **`HexToUInt256` does not check its prefix.** It cannot, while `HexToBytes` aligns in place. A separate strict member could be added for input that is known not to be shared.
4. **`UInt256` as a JSON dictionary key.** Keys are text, and callers differ on whether a word key is decimal or hexadecimal. The converter does not implement `ReadAsPropertyName` or `WriteAsPropertyName` until that is decided.
5. **The version property.** 2.0.0 is recorded in the changelog as intended; the property in `Directory.Build.props` still says 1.0.0.
6. **Overflow-reporting arithmetic** (`AddOverflow`, `SubtractUnderflow`, `MultiplyOverflow`) is deferred to a follow-up.

## Consequences

- A consumer sees none of this until it moves to a commit that contains it. At that point `TakeWord` with a byte offset and `ToUInt256Array` on unaligned input are the two changes that do not show up as compile errors.
- Short-run benchmark of `MulDiv` on 2026-12-26 (Intel Core i9-10900K, .NET 11.0.1, in-process, three iterations, so the figures are rough):

  | Shape | `BigInteger` | `UInt256.MulDiv` | Ratio |
  |---|---:|---:|---:|
  | 256-bit by 160-bit over 224-bit | 325.9 ns, 128 B | 123.1 ns, 0 B | 0.38 |
  | 160-bit price by 128-bit liquidity over 2^96 | 309.4 ns, 112 B | 101.7 ns, 0 B | 0.33 |
  | 256-bit by 256-bit over 2^256 - 1 | 351.1 ns, 144 B | 120.9 ns, 0 B | 0.34 |

  Between a third and two fifths of the `BigInteger` time on these three shapes, with no allocation. An earlier single run of the first shape gave 105.5 ns against 265.5 ns; the spread between runs is as large as the spread between shapes.
