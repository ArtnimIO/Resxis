# Changelog

All notable changes are documented here. Format: Keep a Changelog; SemVer (minor-only release line).

## [Unreleased]

## [0.1.0] - 2026-05-26

### Added
- Incremental source generator that consolidates multiple `.resx` files sharing `Namespace`+`ClassName` `AdditionalFiles` metadata into one `partial` marker class.
- Satellite-assembly-free `IStringLocalizer<T>` (`ResxisStringLocalizer<T>`) backed by compile-time-baked per-culture `FrozenDictionary` tables, registered via the generated `AddResxisLocalization()` extension.
- `ResourceKeys` constants, and opt-in `GenerateValueProperties` static value properties (supports `[Display(ResourceType = typeof(Resources))]`).
- Diagnostics `RESXIS001` (duplicate key), `RESXIS002` (culture file with no neutral sibling), `RESXIS003` (non-string entry skipped).
- Automatic suppression of the SDK's default `EmbeddedResource` glob for Resxis-managed `.resx` files, so no satellite assemblies are produced.

[Unreleased]: https://github.com/ArtnimIO/Resxis/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/ArtnimIO/Resxis/releases/tag/v0.1.0
