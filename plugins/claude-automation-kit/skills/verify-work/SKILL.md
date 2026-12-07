---
name: verify-work
description: Verify repository changes with tests, diff review, and test-integrity checks.
disable-model-invocation: false
---

1. Run `npm test`.
2. Run `npm run verify` when available.
3. Run `git diff --check`.
4. Inspect `git diff --stat` and `git diff`.
5. Reject removals of tests/assertions and additions of skip/todo/disabled markers.
6. Do not finish until verification passes.
