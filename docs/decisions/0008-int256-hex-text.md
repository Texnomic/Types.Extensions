# 0008: `Int256.ToString()` as the `0x` word

Status: proposed; decided by merging or closing its pull request. The recommendation is to close it and keep decimal.

## Context

`UInt256.ToString()` writes `0x` hexadecimal, by ruling. `Int256.ToString()` writes decimal with a leading minus (record 0003). The two types print the same bits in two notations.

## The change in this pull request

`Int256.ToString()`, string interpolation and the format overloads given a null or empty format write the two's complement word: `0x` and exactly 64 lowercase digits, the text `AsHex()` already gives. `ToString("D", ...)` writes decimal as before. `Parse` and `TryParse` are unchanged and read both forms, so either text parses back.

The word is never shortened. `UInt256` drops leading zeros, but a shortened negative value could not be told apart from a positive one.

## For

- One notation for both word types: a value logged from either looks like what a node returns.
- The text is the bits; nothing about it depends on culture.

## Against, and why the recommendation is to close

- A person reading `0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffb2e` cannot see that it is -1234 without counting digits; `-1234` says it. Signed values are mostly amounts and deltas, which are read by people.
- Every built-in signed integer prints decimal by default; generic code and string interpolation expect that.
- The 66-character form is always available as `AsHex()`, so nothing is lost by keeping decimal as the default.
