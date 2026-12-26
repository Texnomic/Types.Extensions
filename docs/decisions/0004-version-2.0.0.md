# 0004: the version is 2.0.0

Status: proposed; decided by merging or closing its pull request.

## Context

Since 1.0.0 the library has changed what existing members return and accept: the 256-bit helpers return `UInt256` and `Int256` instead of `BigInteger`, `TakeWord` takes a word index, the JSON readers throw `JsonException`, and more. The changelog lists them under "Breaking". The project follows Semantic Versioning, under which a breaking change needs a new major version. The version property still said 1.0.0.

## Decision

Set `Version` in `Directory.Build.props` to 2.0.0, and move the unreleased entries of the changelog under a 2.0.0 heading that says plainly that nothing has been published.

This changes a number only. No tag is created, no package is published, and consumers that pin the repository by commit are not affected.

## Consequences

- The assembly and any package built from this commit onward identify themselves as 2.0.0.
- Further breaking changes made before the first 2.0.0 package is published belong under the same heading.
