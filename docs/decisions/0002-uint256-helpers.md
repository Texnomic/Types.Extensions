# 0002: Word decoding returns `UInt256`

- Status: accepted
- Date: 2026-12-26

## Context

[0001](0001-uint256.md) added `UInt256`. The helpers that decode bytes and hex into 256-bit words still returned `System.Numerics.BigInteger`, under names that now clash with the type (`ToUInt256`, `HexToUInt256`, `GetHexUInt256`). The maintainer approved replacing the `BigInteger`-based word handling with `UInt256` on 2026-12-26.

## Decisions

### Return type (ruling, maintainer, 2026-12-26)

`ToUInt256` on `byte[]`, `ReadOnlySpan<byte>` and `Span<byte>`, `ToUInt256Array`, `HexToUInt256` on `string` and `ReadOnlySpan<char>`, and `Utf8JsonReader.GetHexUInt256` return `UInt256`. This is a breaking change, intended for version 2.0.0. The version property lives in `Directory.Build.props` and has not been changed here.

`UInt256` converts implicitly to `BigInteger`, so `BigInteger X = Bytes.ToUInt256();` still compiles. A caller using `var` gets a `UInt256`, whose arithmetic wraps at 2^256 where `BigInteger`'s grew.

The signed members (`ToInt256`, `HexToInt256`, `GetHexInt256`) stay `BigInteger`. There is no `Int256` type.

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

### `HexToUInt256` reads digits directly

`HexToUInt256` skips the two prefix characters, as before, and reads the digits straight into the four limbs. It allocates nothing and does not modify its input. `GetHexUInt256` reads the token's string and calls it.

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

Reads and writes a `UInt256` as a JSON-RPC quantity: `0x`, lowercase, no leading zeros, `0x0` for zero. On read it accepts leading zeros and either letter case, up to 64 digits.

It supports values only. Property names (dictionary keys) are left out on purpose; see the open questions.

## Open questions

1. **Signed and narrowing decoders are inconsistent, and are left as they are.**
   - `ToInt256` takes the sign at the input's own length: one byte `0xff` is -1, not 255.
   - `ToInt32` is unsigned on `byte[]` (`0xff` is 255, and 32 bytes of `0xff` throw `OverflowException`) and signed on spans (-1 for both).
   - Existing callers were read before deciding. Some decode minimal-length byte arrays and rely on the sign being taken at the input's length; others decode fixed 32-byte words. No single rule keeps every current result, so nothing was changed. Tests named "Pinned: ..." hold the current behaviour.
   - Options: (a) read every input as a 256-bit two's complement word, zero-extending shorter input, which is what the ABI and the EVM mean; (b) keep the sign at the input's length everywhere and make `byte[].ToInt32` signed too; (c) leave it and add clearly named members for each meaning.
2. **`UInt256` as a JSON dictionary key.** Keys are text, and callers differ on whether a word key is decimal or hexadecimal. The converter does not implement `ReadAsPropertyName` or `WriteAsPropertyName` until that is decided.
3. **The version property.** 2.0.0 is recorded in the changelog as intended; the property in `Directory.Build.props` still says 1.0.0.

## Consequences

- A consumer sees none of this until it moves to a commit that contains it. At that point `TakeWord` with a byte offset and `ToUInt256Array` on unaligned input are the two changes that do not show up as compile errors.
- Short-run benchmark of `MulDiv` on 2026-12-26 (Intel Core i9-10900K, .NET 11.0.1, in-process, three iterations): `BigInteger` 265.5 ns and 128 B allocated; `UInt256.MulDiv` 105.5 ns and no allocation, a ratio of 0.40.
