# 0010: `UInt256` and `Int256` as JSON dictionary keys

Status: proposed; decided by merging or closing its pull request.

## Context

`HexUInt256JsonConverter` handled values only (record 0002 left the key format open). A `Dictionary<UInt256, T>` could not be serialized or deserialized: System.Text.Json asks the converter for `ReadAsPropertyName` and `WriteAsPropertyName`, and the defaults throw `NotSupportedException`.

## Decision

A key has the same rule and the same written form as a value.

- **Read**: the property name must start with `0x` or `0X` and carry up to 64 hex digits, in either letter case, with or without leading zeros. A padded 64-digit word reads as its value. Anything else is a `JsonException`.
- **Write**: `UInt256` as `0x`-prefixed lowercase hex with no leading zeros; `Int256` as the full word, `0x` and 64 digits.

`Int256` is included because it is the same two lines on its converter.

### Why hex, and why a decimal name is rejected

- The converter is the hex converter. What it writes it must read back, and a key should look like a value of the same type in the same document.
- Nodes write 256-bit keys, storage slots for example, as `0x` hex words.
- An unprefixed name cannot be read safely: `1234` is a decimal number and also a valid hexadecimal word. Accepting it as decimal would silently misread a hex word that happens to have no letters. So an unprefixed name is an error, not a guess.

### Alternative considered and not chosen

"Names read as decimal, or as hex when they carry the prefix, and written as decimal." It suits a consumer whose keys are decimal block numbers or token identifiers. It was not chosen for the reasons above, and because the written form would then differ between a key and a value of the same type. A consumer that needs decimal keys can supply its own small converter for that dictionary.

## Consequences

- Two spellings of one number (`0x1a`, `0x001A`) are the same key; System.Text.Json keeps the last value for a repeated key.
- A bare `0x` as a property name reads as zero, as it does for a value.
