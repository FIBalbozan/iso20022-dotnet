# Changelog

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Before version 1.0.0, a minor version can contain
breaking changes.

## [Unreleased]

## [0.1.0] - 2026-12-26

### Added

- `SepaKit.Core`: IBAN, BIC, currency and money types, transliteration to the SEPA character set, and detection
  of the message version of a file.
- `SepaKit.Validation`: schema validation and a rule engine with rules that can be added and disabled.
- `SepaKit.Pain001`: builder, writer, parser and validator for `pain.001.001.03` and `pain.001.001.09`.
- `SepaKit.Camt053`: streaming reader and validator for `camt.053.001.02` and `camt.053.001.08`.
- `SepaKit.Cli`: the command `iso20022 validate <file>`.

[Unreleased]: https://github.com/FIBalbozan/iso20022-dotnet/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/FIBalbozan/iso20022-dotnet/releases/tag/v0.1.0
