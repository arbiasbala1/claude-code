# Claude Code Automation Toolkit

A repository template for long-running Claude Code work with project guidance, verification,
guard hooks, headless audits, GitHub Actions, and a reusable plugin.

## Included example

`src/medical-plan.js` contains a small Medical Plan validator. `test/medical-plan.test.js`
shows focused behavior and invalid-edge coverage.

```sh
npm test
npm run verify
```

## Long autonomous sessions

Use this workflow:

1. Enter Claude Plan mode and inspect the request before editing.
2. Run `/goal` to establish a measurable target and completion criteria.
3. Use `/compact` when context becomes large, preserving the goal and open decisions.
4. Use rewind only to undo a specific change or turn, not to discard unrelated work.
5. End with `npm run verify`, a diff review, and a clean commit when requested.

## Permission modes

- **Manual**: approve each tool call; use for unfamiliar repositories or sensitive operations.
- **Accept Edits**: allow file edits but retain command approval; use for routine implementation.
- **Plan**: no implementation edits; use for investigation and design.
- **Auto**: allow bounded, verified operations; use only for trusted, repeatable tasks such as
  tests and the verification skill. Never use Auto for credentials or destructive Git operations.

Project commands under `.claude/settings.json` are allow-listed for read/test workflows.

## Hooks

- `.claude/hooks/block-main-push.mjs` blocks `git push` commands that target `main` or `master`.
- `.claude/hooks/stop-on-failed-tests.mjs` blocks Claude from stopping when `npm test` fails.

Hooks receive JSON over stdin and communicate blocking via exit code `2`.

## Verification

`npm run verify` runs tests, `git diff --check`, and a test-integrity check. It also prints
the diff summary and exact diff for final review.

The `/verify-work` skill in `.claude/skills/verify-work/SKILL.md` provides the same process
as an explicit Claude workflow.

## Scheduled headless audit

Install the Claude CLI and authenticate it, then run:

```sh
npm run audit:dependencies
```

The command uses `claude -p` and writes `audit/dependency-audit.md`. The
`.github/workflows/dependency-audit.yml` workflow runs the audit daily and supports manual
dispatch.

## GitHub review trigger

Add `ANTHROPIC_API_KEY` to repository Actions secrets. Comment `@claude review` on a pull
request or PR review thread to trigger the Claude review workflow.

## Installing the plugin

The reusable plugin is in `plugins/claude-automation-kit/`. Install it through the Claude Code
plugin mechanism as a local plugin directory or publish the directory in a team plugin
marketplace. It includes:

- `skills/verify-work/`
- `commands/goal.md`
- guard hooks

## Claude Academy course examples

This repository already demonstrates Claude Code project workflows, an MCP server, and an
agent skill. Small examples for the topics not previously covered are included as follows:

| Course topic | Example |
|---|---|
| Claude Code 101 and Claude Code in Action | This repository's instructions, hooks, verification workflow, and plugin |
| Model Context Protocol | [`employee-management-mcp/`](./employee-management-mcp/): full tools/resources/prompts example and a one-tool Inspector/Claude Code demo |
| Agent Skills | `.claude/skills/verify-work/` and the installable plugin skill |
| Subagents | `.claude/agents/employee-mcp-reviewer.md`: bounded, read-only MCP review agent |
| Claude API | `employee-management-mcp/src/employee_management_mcp/claude_api.py`: Messages API call over synthetic data |
| Evals | `employee-management-mcp/evals/`: synthetic cases, exact-field grader, and pass threshold |
