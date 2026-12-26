# 0006: one rule for `ToInt32` and `ToInt64` on bytes

Status: proposed; decided by merging or closing its pull request.

## Context

The signed narrow decoders did not agree with each other:

| Member | Rule it used | `[0xff]` | `[0xff, 0xff, 0xff, 0xff]` | 32 bytes of `0xff` |
|---|---|---|---|---|
| `byte[].ToInt32` | unsigned at any length | 255 | `OverflowException` | `OverflowException` |
| `byte[].ToInt64` | two's complement at the input's own length | -1 | -1 | -1 |
| span `ToInt32` | two's complement at the input's own length | -1 | -1 | -1 |
| span `ToInt64` | did not exist | | | |

Two things followed. `Value.ToBytes().ToInt32()` did not round-trip a negative `int` on an array, although the same call round-tripped a negative `long`. And one byte `0xff` was 255 or -1 depending on the receiver, while `ToInt256` reads it as 255 by ruling (record 0002).

## Decision

One rule, implemented once on `ReadOnlySpan<byte>` and forwarded to from `byte[]` and `Span<byte>`:

- An input of **exactly the result's width** (4 bytes for `ToInt32`, 8 for `ToInt64`) is two's complement. This is the form `int.ToBytes()` and `long.ToBytes()` write, so they round-trip, negative values included.
- An input of **exactly 32 bytes** is an ABI word: two's complement with the sign at bit 255, as `ToInt256` reads it. A sign-extended negative `int32` or `int64` word reads as its value.
- **Any other length** is an unsigned value, zero-extended: one byte `0xff` is 255. This is the rule `ToInt256` applies to input shorter than a word.
- A value that does not fit the result throws `OverflowException`.

`ToUInt32` and `ToUInt64` are unchanged: an unsigned value of any length, `OverflowException` when it does not fit. The spans gain `ToInt64`, `ToUInt64` and `ToBool`, so the three receivers offer the same members.

## Alternatives not taken

- **Always unsigned.** Simplest to state, and what was first proposed. Rejected because a signed decoder that can never return a negative number breaks `long.ToBytes().ToInt64()` for negative values, which works today, and cannot read a negative ABI word.
- **Two's complement at the input's own length, everywhere.** Keeps every round trip, but makes one byte `0xff` equal -1, against the reading already ruled for `ToInt256`.

## What changes for a caller

| Call | Before | Now |
|---|---|---|
| `byte[].ToInt32` of 4 bytes `ffffffff` | `OverflowException` | -1 |
| `byte[].ToInt32` of a 32-byte word holding -1 | `OverflowException` | -1 |
| `byte[].ToInt64` of `ff` | -1 | 255 |
| `byte[].ToInt64` of 5 bytes `ffffffffff` | -1 | 1099511627775 |
| span `ToInt32` of `ff` | -1 | 255 |
| span `ToInt32` of 8 bytes of `ff` | -1 | `OverflowException` |
| `HexToInt64("0xff")`, `GetHexInt64` of `"0xff"` | -1 | 255 |
| Any 4-byte, 8-byte (for `ToInt64`) or 32-byte input on a span | unchanged | unchanged |
| A 32-byte word holding a small positive number, any receiver | unchanged | unchanged |
