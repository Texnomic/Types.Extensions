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
| `(ulong)Value` throws when it does not fit | The same, since record 0003 (it kept the low 64 bits in unchecked code before that) | `TryToUInt64` to report instead of throwing; `ToUInt64()` for the low bits |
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

### `HexToUInt256` reads digits directly and accepts the aligned prefix

`HexToUInt256` on `string` and `ReadOnlySpan<char>` requires its first two characters to be `0x`, `0X` or `00`, and reads the digits after them straight into the four limbs. It allocates nothing and does not modify its input. Anything else in the first two characters, text shorter than two characters, or a character that is not a hex digit, is a `FormatException`. A bare prefix with no digits is zero.

`00` is accepted because of the next section: a string that has been through `HexToBytes` reads `00abc` instead of `0xabc`, and has to parse to the same value. A check for `0x` alone was tried during review and failed for exactly that reason, on a pooled string that another reader had aligned. Before this change the two characters were dropped without being looked at, so `"1234"` read as `0x34`; that is now an error, and is listed as breaking. No caller in the repositories that use this library passes unprefixed hex.

### `GetHexUInt256` and the JSON converter are strict, and read UTF-8

`Utf8JsonReader.GetHexUInt256` and `HexUInt256JsonConverter` are where untrusted JSON arrives, so they check what the string members cannot:

- The token must be a JSON string or a property name. A number, `null`, a boolean or a container is rejected.
- The value must start with `0x` or `0X`, followed by at most 64 hex digits in either letter case, leading zeros allowed.
- A bare `0x` is read as zero. JSON-RPC says a quantity has at least one digit; the lenient reading is kept because an empty value was zero before this change and nodes do return bare prefixes for empty data. This is listed under open questions.

They parse the token's UTF-8 bytes directly. No string is created and the shared string pool is not used, so the result cannot depend on a pooled string that `GetHexBytes` has aligned in place. JSON escape sequences are decoded first (`"0x\u0031"` is 1), and a value split across buffer segments is read whole.

Both report every malformed value as `JsonException`, with the specific cause as the inner exception: `InvalidOperationException` for a wrong token, `FormatException` for a missing prefix or a bad digit, `ArgumentException` for more than 64 digits. The reader extensions exist to be called from converters during deserialization, and `System.Text.Json` wraps only its own reader's errors, not ones thrown by user code; a caller that catches `JsonException` around deserialization would otherwise miss these. `GetHexInt256` reads through `GetHexUInt256` and so accepts and rejects exactly the same input.

**One rule for every reader extension.** `GetHexBytes`, both `GetHexBigDecimal` overloads, `GetHexUInt64`, `GetHexInt64`, `GetHexUInt32` and `GetHexInt32` follow the same rule: whatever they used to throw now arrives as `JsonException` with the original as the inner exception. That is `FormatException` for a bad digit, `OverflowException` for a value too large for the narrow type, `ArgumentOutOfRangeException` for an empty string and `IndexOutOfRangeException` for a single character. `HexBigIntegerJsonConverter` and `HexByteArrayJsonConverter` read through `GetHexBytes` and so do the same.

The set of wrapped exception types is an explicit list in one place, shared by all eight readers: `FormatException`, `OverflowException`, `ArgumentException` (which covers `ArgumentOutOfRangeException`), `IndexOutOfRangeException`, and `InvalidOperationException` for a wrong token. These are the types the readers were measured to throw on bad input. Anything else is left to propagate as it is, so that a defect in this library is not reported to the caller as malformed JSON.

Consumer action: code that catches `OverflowException` or `FormatException` around deserialization must catch `JsonException`, and may inspect `InnerException` to tell "not hex" from "does not fit". The typical case is a contract call whose 32-byte result is read into a 32-bit integer.

**What those older readers accept is not changed**, and is looser than the two word readers: they do not check the token type, and they drop the first two characters without looking at them. A JSON number reads as zero, and the unprefixed string `"1234"` reads as `0x34`. Tests named "Pinned: ..." hold this. Whether to make them strict is an open question below.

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

### Signed 256-bit values: read a full word, write a full word (ruling, maintainer, 2026-12-26)

`ToInt256` on the three byte receivers, `HexToInt256` and `GetHexInt256` read the input as a 256-bit two's complement word: shorter input is zero-extended, and the sign is bit 255. More than 32 bytes throws `ArgumentException`. Before, the sign was taken at the input's own length. The change is in its own commit so that it can be reverted alone. The narrow decoders (`ToInt32`, `ToInt64`) are not changed; see the open questions.

**What the evidence shows about callers.** An earlier version of this record said some callers rely on the sign being taken at the input's length. That was wrong. Every call site of `ToInt256` that could be found in the repositories that use this library passes exactly 32 bytes: ABI word readers, and an interpreter whose stack left-pads every item to 32 bytes before it is read. For 32-byte input the two rules give the same result. No caller of `HexToInt256` or `GetHexInt256` was found.

**What the evidence shows about round trips.** `BigInteger.ToBytes()` writes a non-negative value as unsigned bytes and a negative one as minimal-length two's complement. So -1 and 255 are both the single byte `0xff`, and no reader can tell them apart. Neither rule round-trips every value (big-endian shown; little-endian is the same bytes reversed):

| Value | `ToBytes()` | Read back, sign at input length (before) | Read back, zero-extended to 256 bits (now) |
|---|---|---:|---:|
| 0 | `00` | 0 | 0 |
| 255 | `ff` | **-1** | 255 |
| -1 | `ff` | -1 | **255** |
| -128 | `80` | -128 | **128** |
| -129 | `ff7f` | -129 | **65407** |
| -2^31 | `80000000` | -2^31 | **2^31** |
| 2^255 - 1 | `7fff...ff` (32 bytes) | 2^255 - 1 | 2^255 - 1 |
| -2^255 | `8000...00` (32 bytes) | -2^255 | -2^255 |

The previous rule lost every non-negative value whose top byte has its high bit set; the current rule loses every negative value shorter than 32 bytes. A test, `ToBytesToInt256RoundTrip`, pins both columns. One caller does write a possibly negative result with `ToBytes()` and read it back with `ToInt256`: the interpreter above. Its stack zero-pads the minimal bytes to 32 before the read, so a negative result comes back positive under both rules; that is in its own code and neither rule changes it.

**Ruling.** Reading stays as it is: a full 256-bit two's complement word. The write side gains members that produce exactly such a word, and `BigInteger.ToBytes()`, `TryWriteBytes()` and `AsPaddedHex()` are left unchanged:

- `BigInteger.ToInt256Bytes(IsBigEndian = true)`: 32 bytes of two's complement, sign-extended.
- `BigInteger.TryWriteInt256Bytes(Destination, out BytesWritten, IsBigEndian = true)`: the same into a span; `false` when the span is shorter than 32 bytes.
- `BigInteger.AsInt256Hex(Prefixed = true)`: the same word as 64 lowercase hex digits.

All three throw `OverflowException` for a value below -2^255 or above 2^255 - 1.

**A signed value must be written with these members to read back.** -1 written with `ToInt256Bytes()` is 32 bytes of `0xff` and reads back as -1; written with `ToBytes()` it is the single byte `0xff`, which `ToInt256` reads as 255, the same as 255 itself. `ToInt256Bytes` and `ToInt256` round-trip every value from -2^255 to 2^255 - 1 in both byte orders; tests cover the table above and 5,000 random values. The pinned test for `ToBytes()` stays, to hold its unchanged behaviour.

No unsigned counterpart was added: `UInt256.ToBytes()` and `TryWriteBytes()` already write an unsigned word as exactly 32 bytes.

The two options not taken were to revert to the sign at the input's own length, and to keep the read rule while only documenting that `ToBytes()` and `ToInt256` are not a pair.

### Additions to `UInt256` for callers porting from `BigInteger`

- `AsHex(Prefixed)` and `AsPaddedHex(Width, Prefixed)`, with exactly the text the `BigInteger` extensions give for the same value. They exist so that call sites written against a decoded `BigInteger` keep compiling and printing the same.
- `FromInt64`, which throws `OverflowException` on a negative value; an `int` widens to it. It is a method and not a conversion operator. Explicit operators from `int` and `long` were added and then removed during review: with them, `(UInt256)SomeUInt` became ambiguous between the `long` operator and the implicit `ulong` one, and `(UInt256)SomeByte`, `SomeUShort` and `SomeChar` between the `int` and `long` ones (error CS0457), although all four compiled before. A compile probe over every integer type confirmed that the set of casts and assignments that compile is now exactly what it was before this change: `byte`, `ushort`, `uint`, `ulong`, `char` and integer literals convert; `sbyte`, `short`, `int` and `long` variables do not, and go through `FromInt64`. Tests hold the cases that compile. The swapped calls of 0001 (`ShiftLeft(Value, 8)` and the others) still fail with CS1503.
- `TryToInt32`, `TryToInt64`, `TryToUInt64`: narrowing that reports failure. Rule of use: a shift count or byte index saturates (`ToInt32Saturating`), because a huge count has a defined result; a memory offset, a length or a jump destination must fail (`TryToInt32`), because there is no meaningful substitute.
- `IsSignBitSet` and `ToSignedBigInteger()`: bit 255, and the word as a signed integer from -2^255 to 2^255 - 1, for display and tracing. The name is not `IsNegative`, because the type is unsigned and a value is negative only under one reading of it.

## Open questions

1. **The narrow decoders are inconsistent, and are left as they are.**
   - `ToInt32` is unsigned on `byte[]` (`0xff` is 255, and 32 bytes of `0xff` throw `OverflowException`) and signed at the input's own length on spans (-1 for both).
   - `ToInt64` on `byte[]` is signed at the input's own length.
   - Callers rely on both forms: some decode offsets and lengths from arrays and need the unsigned reading, others decode words from spans. Tests named "Pinned: ..." hold the current behaviour.
   - Options: (a) make all of them unsigned and add signed variants by name; (b) make all of them 256-bit two's complement like `ToInt256`; (c) leave them.
2. **A bare `0x` is zero** in `HexToUInt256`, `GetHexUInt256` and the converter. Strict JSON-RPC would reject it.
3. **`HexToUInt256` accepts `00` as a prefix.** It has to, while `HexToBytes` aligns in place, so unprefixed hex that happens to start with `00` is read as if prefixed.
7. **Leniency of the older reader extensions.** `GetHexBytes`, `GetHexBigDecimal` and the narrow readers read a JSON number as zero and accept an unprefixed string, dropping its first two characters. Making them require a string token and the prefix, as `GetHexUInt256` does, would be a further breaking change.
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
