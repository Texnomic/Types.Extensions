# 0005: the older hex readers are strict

Status: proposed; decided by merging or closing its pull request.

## Context

`GetHexUInt256` and `GetHexInt256` require a string token with the `0x` prefix and report anything else as a `JsonException` (record 0002). The older readers did not: `GetHexBytes` took the token's raw text whatever its type and dropped its first two characters without looking at them, and `GetHexUInt64`, `GetHexInt64`, `GetHexUInt32`, `GetHexInt32`, both `GetHexBigDecimal` overloads and the `BigInteger` and `byte[]` converters all read through it. So the JSON number `26` read as zero, `true` and `null` read as zero or an empty array, and the string `"1234"` read as `0x34`. A wrong value was returned where the input was not what the caller thought.

## Decision

`GetHexBytes` checks the token before decoding it: it must be a string or a property name, and its first two bytes must be `0x` or `0X`. Anything else throws `JsonException`, with `InvalidOperationException` (wrong token) or `FormatException` (no prefix) inside. Every member that reads through it follows.

The check reads the token's own bytes and not the pooled string, because `HexToBytes` aligns an odd-length string in place, which overwrites the prefix of a pooled string for the next reader.

## Not changed

- A bare `"0x"` is still an empty value, zero for the numeric readers.
- What follows the prefix is decoded as before; `HexToBytes` is untouched.
- These readers still decode the token's raw bytes, so a value written with JSON escape sequences is rejected, as it always was. `GetHexUInt256` unescapes.

## Risk

A caller that depended on the leniency, for example by reading a field that a server sometimes sends as a JSON number, now gets an exception. Whether any consumer does is not known at the time of writing and should be confirmed before this is merged.
