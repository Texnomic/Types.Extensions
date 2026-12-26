# 0007: a bare `0x` is not a number

Status: proposed; decided by merging or closing its pull request. The recommendation is to close it and keep the current behaviour.

## Context

`HexToUInt256`, `HexToInt256`, `GetHexUInt256`, `GetHexInt256` and the two word converters read the text `0x`, a prefix with no digits, as zero. `UInt256.Parse("0x")` and `Int256.Parse("0x")` reject it.

## The change in this pull request

The fixed-width word members require at least one digit after the prefix. `HexToUInt256` and `HexToInt256` throw `FormatException`; the readers and converters throw `JsonException` with that inside. Members that read bytes are not changed: `HexToBytes` and `GetHexBytes` read `0x` as empty data, and an empty buffer is still zero through `ToUInt256` and `ToInt256`.

## For

- The JSON-RPC specification defines a quantity as having at least one digit: zero is `0x0`, and `0x` is listed as invalid.
- It matches `Parse`, which already rejects it.
- A field that arrives empty by mistake is reported, not read as zero.

## Against, and why the recommendation is to close

- Nodes do return `0x` for empty data, for example the result of a call to an address with no code, or an empty storage read on some clients. A caller that reads such a result as a number gets zero today, which is usually what is meant, and would get an exception.
- Being lenient here returns a value that is right in the common case, unlike the leniency removed in record 0005, which returned wrong values.

If strictness is wanted only for JSON-RPC quantities and not for call results, the better shape is a separate strict member, not a change to these.
