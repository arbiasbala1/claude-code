# CLAUDE.md

## Project purpose

This repository packages a Claude Code autonomy toolkit: project instructions, verification,
guard hooks, scheduled audits, GitHub Actions integration, and a reusable plugin.

## Architecture

- `src/`: application code. Keep pure domain rules separate from I/O.
- `test/`: Node test-runner tests covering behavior and regressions.
- `.claude/`: Claude Code project configuration and verification logic.
- `.claude/hooks/`: executable hook entry points.
- `.claude/skills/`: Claude skills used by the project.
- `plugins/claude-automation-kit/`: team-installable plugin package.
- `scripts/`: headless automation and maintenance entry points.
- `.github/workflows/`: repository automation.

## Conventions

- Use ES modules and semicolons in JavaScript.
- Use descriptive, lowercase kebab-case filenames.
- Prefer small pure functions with explicit inputs and outputs.
- Add focused tests for behavior changes and edge cases.
- Do not weaken, skip, or remove failing tests to make verification pass.

## Working mode

1. Use Plan mode for investigation and implementation planning.
2. Use `/goal` to define a measurable session target.
3. Make scoped changes; keep unrelated files untouched.
4. Run `npm test`, then `npm run verify`.
5. Inspect `git diff --stat` and `git diff` before finishing.
6. Never commit generated secrets or credentials.

## Git workflow

- Branch names use `feat/<short-description>` or `fix/<short-description>`.
- Do not push directly to `main`.
- Commit only after tests pass and the diff has been reviewed.
- Commit messages use imperative present-tense language.
