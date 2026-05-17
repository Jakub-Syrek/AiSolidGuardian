# AiSolidGuardian

[![Tests](https://github.com/Jakub-Syrek/AiSolidGuardian/actions/workflows/tests.yml/badge.svg)](https://github.com/Jakub-Syrek/AiSolidGuardian/actions/workflows/tests.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](#-license)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/)

A professional commit-level code reviewer that scores every meaningful git
commit against the **SOLID** principles and proposes appropriate **design
patterns** — powered by the Claude API.

`aisg` reads the diff of a single commit, decides whether the change is
substantive enough to deserve a review, and asks Claude to grade it. Micro
commits (docs only, whitespace, generated files, sub-threshold size) are
skipped silently so your CI logs stay clean.

## ⚡ Quick start

```powershell
# Install the .NET 8 SDK, then:
git clone https://github.com/Jakub-Syrek/AiSolidGuardian
cd AiSolidGuardian

# Set your Claude API key (Windows PowerShell)
$env:ANTHROPIC_API_KEY = "sk-ant-..."

# Restore and run against the HEAD commit of your repository
dotnet run --project src/AiSolidGuardian -- analyze HEAD --repo C:\path\to\repo
```

For Markdown or JSON output:

```powershell
dotnet run --project src/AiSolidGuardian -- analyze HEAD `
  --repo C:\path\to\repo --format Markdown --output review.md
```

## 🎯 Features

- **SOLID grading** — every commit gets a per-principle status (`ok` /
  `warning` / `violation`) plus an overall 0..10 score.
- **Design pattern suggestions** — Claude proposes patterns (Strategy,
  Decorator, Factory, …) with rationale and a short refactor sketch — but
  only when one would clearly improve the change.
- **Micro-commit filter** — skips commits below configurable size,
  whitespace-only changes, doc-only changes, and globbed files (lockfiles,
  `bin/`, `obj/`, generated code…).
- **Multiple reporters** — beautiful console output via Spectre.Console,
  Markdown (great for PR comments), or JSON (ideal for CI pipelines).
- **Prompt caching** — the analytic system prompt is sent with an
  `ephemeral` cache breakpoint, so repeated runs cost ~10% of the first
  call's input tokens.
- **Diff hygiene** — context lines and a hard byte cap keep the request
  inside the model's context window.

## 🏗️ Architectural strengths

- **SOLID by design**: every service is a single-responsibility interface
  with a constructor-injected implementation; reporters compose through
  `IEnumerable<IAnalysisReporter>`.
- **Result&lt;T&gt;** discriminated-union return type replaces exceptions
  for control flow.
- **Microsoft.Extensions.Hosting** + `Microsoft.Extensions.DependencyInjection`
  for a standard .NET DI surface.
- **System.CommandLine** for typed, self-documenting CLI parsing.
- **Serilog** for structured logs.
- **XML documentation** on every public surface.

## 🚀 CLI reference

```
aisg analyze [<commit>] [options]

Arguments:
  <commit>            Commit SHA, ref name, or HEAD [default: HEAD]

Options:
  -r, --repo <path>      Repository path (default: current directory)
  -f, --format <format>  Console (default), Markdown, or Json
  -o, --output <path>    Write the report to a file (Markdown/Json)
  -c, --config <path>    Path to an appsettings.json overlay
  -?, -h, --help         Show help and usage information
```

Exit codes:

| Code | Meaning                                |
| ---- | -------------------------------------- |
| `0`  | Commit analyzed (or skipped cleanly).  |
| `1`  | Unhandled exception.                   |
| `2`  | Git/Claude/parsing failure.            |

## 🔧 Configuration

The CLI reads its defaults from `appsettings.json` shipped next to the
binary. Override values via:

1. An additional JSON file passed with `--config`.
2. Environment variables prefixed with `AISG_`, e.g.
   `AISG_Guardian__Model=claude-opus-4-7`.

```jsonc
{
  "Guardian": {
    "Model": "claude-sonnet-4-6",
    "MaxOutputTokens": 4096,
    "Temperature": 0.2,
    "RequestTimeoutSeconds": 120,
    "Reporter": "Console",
    "MicroCommit": {
      "MinChangedLines": 10,
      "IgnoreWhitespaceOnly": true,
      "SkipFileGlobs": [ "**/bin/**", "**/obj/**", "**/package-lock.json" ],
      "DocOnlyExtensions": [ ".md", ".txt", ".rst" ]
    },
    "Diff": { "MaxBytes": 120000, "ContextLines": 3 }
  }
}
```

`ANTHROPIC_API_KEY` must be present in the environment — it is never read
from configuration files to avoid accidental commits of secrets.

## 🧪 Testing

```powershell
dotnet test
```

The test suite covers:

- Result&lt;T&gt; success/failure semantics.
- Glob matching (single-star, double-star, root-level matches).
- Micro-commit filter rules (threshold, docs-only, whitespace-only,
  empty-after-filter).
- Markdown reporter rendering for analyzed and skipped commits.
- Orchestrator delegation to filter, analyzer, and reporter.

## 🔖 Versioning

Semantic versioning (`MAJOR.MINOR.PATCH`) controlled by the project's
`<Version>` element. Tag releases as `vX.Y.Z`.

## 📚 Documentation

- [CHANGELOG.md](CHANGELOG.md) — release notes.
- [SECURITY.md](SECURITY.md) — vulnerability reporting and best practices.
- [ABOUT.md](ABOUT.md) — short project pitch.

## 📄 License

MIT — see [LICENSE](LICENSE).

## Support

Bugs and feature requests via
[GitHub Issues](https://github.com/Jakub-Syrek/AiSolidGuardian/issues).

---
