# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-05-17

### Added

- Initial release of AiSolidGuardian.
- `aisg analyze` CLI command with Console, Markdown, and JSON reporters.
- Micro-commit filter (size threshold, whitespace-only, docs-only, glob skip).
- LibGit2Sharp-backed diff extraction with byte cap and context-line tuning.
- Claude API integration with ephemeral prompt caching on the system prompt.
- Strongly typed `GuardianOptions` bound from `appsettings.json` + env vars.
- xUnit + FluentAssertions + NSubstitute test suite covering filter, glob
  matcher, reporter, orchestrator, and `Result<T>` semantics.

[Unreleased]: https://github.com/Jakub-Syrek/AiSolidGuardian/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/Jakub-Syrek/AiSolidGuardian/releases/tag/v0.1.0
