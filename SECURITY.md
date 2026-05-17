# Security Policy

## Supported versions

| Version | Supported |
| ------- | --------- |
| 0.1.x   | ✅        |

## Reporting a vulnerability

Please **do not open a public issue** for security reports.

Email the maintainer privately at **jakubvonsyrek@gmail.com** with:

- A description of the vulnerability.
- Steps to reproduce (or a proof of concept).
- The affected version(s).
- The impact you believe it has.

You can expect an initial response within **5 business days**. A fix
timeline depends on severity; high-severity issues are prioritized.

## Best practices for users

- **Never commit your `ANTHROPIC_API_KEY`** to the repository. AiSolidGuardian
  reads it exclusively from the `ANTHROPIC_API_KEY` environment variable.
- Run `aisg` in a least-privilege CI environment when used as part of a
  pipeline; the binary needs read-only access to your repository plus
  outbound HTTPS to `api.anthropic.com`.
- Review the diff returned by Claude before acting on its suggestions —
  the model can hallucinate fixes that look plausible but are wrong.
- Pin the Claude model in `appsettings.json` so behaviour is reproducible
  across runs.

## Security measures in the code

- API keys are never read from configuration files, only from environment
  variables, to avoid accidental check-ins.
- All HTTP requests use HTTPS to Anthropic's official endpoint.
- Diff payloads are size-capped (`Diff.MaxBytes`) before being sent.
- LibGit2Sharp opens repositories read-only; AiSolidGuardian never writes
  to the user's git store.

## Dependencies

We pin all NuGet dependencies in `*.csproj` files. Run `dotnet list package
--vulnerable` periodically to check for known CVEs.
