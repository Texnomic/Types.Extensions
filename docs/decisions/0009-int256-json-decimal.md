# 0009: `Int256` in JSON as a decimal string

Status: proposed; decided by merging or closing its pull request. The recommendation is to close it and keep the `0x` word.

## Context

`HexInt256JsonConverter` (record 0003) wrote an `Int256` as its two's complement word: `0x` and 64 hex digits, -5 being `0xffff…fffb`. No JSON-RPC method returns a bare signed quantity, so there is no outside format to match; the choice is the library's.

## The change in this pull request

The converter is replaced by `DecimalInt256JsonConverter`. An `Int256` is written as a JSON string holding a decimal integer with a leading minus when negative: `"-5"`.

- It is a string, not a JSON number, because most JSON parsers hold numbers as 64-bit floating point and would lose every digit past the sixteenth.
- On read, only ASCII digits with an optional leading `-` are accepted. A JSON number, a `+`, white space, a separator, an exponent, a `0x` word and a value out of range are all `JsonException`.
- The class is renamed because "Hex" would be wrong. The old name is not kept as an alias: an alias that wrote a different format under the old name would be worse than a compile error.

## For

- A person reading the JSON sees `-5`.
- It is the form most indexing and analytics stores take for a signed amount.

## Against, and why the recommendation is to close

- The `0x` word is exactly what an ABI-encoded `int256` looks like, so a value can be compared with raw call data by eye, and `HexUInt256JsonConverter` already writes hex for the unsigned type.
- The word cannot be misread: a decimal string is one accidental `double` conversion away from losing precision in a consumer written in another language.
- It is a second breaking change to a converter that is a day old, with a rename.

A caller that wants decimal in one place can call `ToString("D", null)` there without changing the default.
