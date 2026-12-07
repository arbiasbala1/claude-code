---
name: verify-work
description: Verify the implementation by running tests and reviewing the exact diff without weakening tests.
disable-model-invocation: false
---

# Verification skill

Run the repository verification entry point:

```sh
npm run verify
```

Then confirm all of the following:

1. All tests pass.
2. `git diff --check` reports no whitespace errors.
3. The diff contains no removed test cases or assertions.
4. No test was changed to `.skip`, `.todo`, or otherwise disabled.
5. Generated, secret, or credential-bearing files are not staged or changed.

Do not end the session if any check fails. Report the failing command, relevant diff, and
the smallest next corrective action.
