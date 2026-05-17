# Branch protection

`master` must be configured in **Settings → Branches → Branch protection rules** as follows:

## Required settings

- **Require a pull request before merging** — yes
  - Required approving reviews: 0 (single-maintainer repo)
  - Dismiss stale reviews on new commits: yes
- **Require status checks to pass before merging** — yes
  - Required checks:
    - `tests / Build & Test`
    - `tests / Code Quality & Authorship`
  - Require branches to be up to date before merging: yes
- **Require linear history** — yes (squash or rebase only)
- **Require signed commits** — optional (recommended)
- **Include administrators** — yes
- **Allow force pushes** — no
- **Allow deletions** — no

## Why

These settings enforce:

- Conventional Commits flow through `tests.yml` so the auto-versioning workflow can parse history reliably.
- No third-party / AI co-author lines slip past `Code Quality & Authorship`.
- Tests must pass before any merge, even from administrators.
