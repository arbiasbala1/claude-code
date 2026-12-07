#!/usr/bin/env node

import fs from "node:fs";

const input = fs.readFileSync(0, "utf8");
let command = "";

try {
  const event = JSON.parse(input);
  command = event.tool_input?.command || "";
} catch {
  process.exit(0);
}

const pushPattern = /(?:^|&&|;|\||\n)\s*(?:git\s+push\b)/i;
const mainPattern = /\b(?:main|master)\b/i;

if (pushPattern.test(command) && mainPattern.test(command)) {
  console.error(
    "Blocked: direct git push to main/master is prohibited. Push to a feature branch instead.",
  );
  process.exit(2);
}
