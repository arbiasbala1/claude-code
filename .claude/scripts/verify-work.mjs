import { spawnSync } from "node:child_process";

function run(command, args) {
  return spawnSync(command, args, {
    cwd: process.cwd(),
    encoding: "utf8",
    shell: process.platform === "win32" && command === "npm.cmd",
  });
}

const npmCommand = process.platform === "win32" ? "npm.cmd" : "npm";
const test = run(npmCommand, ["test"]);

process.stdout.write(test.stdout || "");
process.stderr.write(test.stderr || "");

if (test.status !== 0) {
  console.error("\nVerification failed: tests do not pass.");
  process.exit(1);
}

const diffCheck = run("git", ["diff", "--check"]);
process.stderr.write(diffCheck.stderr || "");
if (diffCheck.status !== 0) {
  console.error("\nVerification failed: git diff has whitespace errors.");
  process.exit(1);
}

const testDiff = run("git", [
  "diff",
  "--",
  "*.test.*",
  "test/**",
  "**/*.test.*",
]);
const weakeningPatterns = [
  /^\-\s*(test|it)\.skip\b/m,
  /^\-\s*(test|it)\.todo\b/m,
  /^\-\s*(test|it)\s*\(/m,
  /^\-\s*assert\b/m,
];

// A test weakening can be an explicit skip/todo or deletion of test assertions.
// Since `git diff` is read-only here, verification never mutates test coverage.
const weakenedTest = weakeningPatterns.some((pattern) =>
  pattern.test(testDiff.stdout || ""),
);

if (weakenedTest) {
  console.error(
    "\nVerification failed: test removals or disabled tests were detected.",
  );
  process.exit(1);
}

const diffStat = run("git", ["diff", "--stat"]);
const diff = run("git", ["diff", "--"]);
const status = run("git", ["status", "--short"]);

console.log("\n--- git diff --stat ---");
console.log(diffStat.stdout || "(no changes)");
console.log("--- git diff ---");
console.log(diff.stdout || "(no content)");
console.log("--- git status --short ---");
console.log(status.stdout || "(clean)");

console.log("\nVerification passed: tests, diff check, and test-integrity check.");
