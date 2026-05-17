# AiSolidGuardian

AiSolidGuardian is a .NET 8 command-line tool that turns every git commit
into a SOLID + design-pattern code review. It uses the Claude API as the
reviewer.

It is built for engineers who care about long-term code health and want a
mechanical second pair of eyes on every change that lands — without
paying review fatigue for micro commits (docs, whitespace, lockfile
churn). The tool filters those out automatically and asks Claude to focus
on the changes that actually matter.

Output formats include a Spectre.Console rich console report, Markdown
suitable for posting on a pull request, and structured JSON for CI
pipelines.

## At a glance

- **.NET 8 / C# 12**, fully SOLID + DI.
- **Claude API** integration (Sonnet 4.6 by default; configurable).
- **xUnit + FluentAssertions + NSubstitute** test suite.
- **GitHub Actions** CI with auto-versioning on merge to `main`.
- **English-only** source, comments, commits, and docs.

## Author

Jakub Syrek &lt;jakubvonsyrek@gmail.com&gt;
