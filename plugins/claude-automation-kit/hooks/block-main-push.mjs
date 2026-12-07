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

if (/(?:^|&&|;|\||\n)\s*git\s+push\b/i.test(command) &&
    /\b(?:main|master)\b/i.test(command)) {
  console.error("Blocked: direct git push to main/master is prohibited.");
  process.exit(2);
}
