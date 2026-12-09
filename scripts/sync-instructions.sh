#!/usr/bin/env sh
# CLAUDE.md is the single source of the assistants' instructions; AGENTS.md, CURSOR.md and
# .github/copilot-instructions.md are copies of it. Run after every change to CLAUDE.md.
set -e
cd "$(dirname "$0")/.."
for target in AGENTS.md CURSOR.md .github/copilot-instructions.md; do
  cp CLAUDE.md "$target"
  echo "→ $target"
done
