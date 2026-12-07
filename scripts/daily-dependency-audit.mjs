import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";

const prompt = [
  "Audit this repository's dependency manifest and lockfiles.",
  "Report outdated, vulnerable, or unused direct dependencies.",
  "Do not modify dependencies unless a fix is explicitly and safely validated.",
  "Write a concise dated report to audit/dependency-audit.md.",
].join(" ");

const claude = process.platform === "win32" ? "claude.cmd" : "claude";
const result = spawnSync(claude, [
  "-p",
  prompt,
  "--output-format",
  "text",
], {
  cwd: process.cwd(),
  encoding: "utf8",
  shell: process.platform === "win32",
});

if (result.error) {
  console.error(`Could not start Claude CLI: ${result.error.message}`);
  process.exit(1);
}

process.stdout.write(result.stdout || "");
process.stderr.write(result.stderr || "");

if (result.status !== 0) {
  process.exit(result.status || 1);
}

fs.mkdirSync(path.join(process.cwd(), "audit"), { recursive: true });
fs.writeFileSync(
  path.join(process.cwd(), "audit", "dependency-audit.md"),
  `# Dependency audit\n\nDate: ${new Date().toISOString().slice(0, 10)}\n\n${result.stdout || ""}\n`,
);
