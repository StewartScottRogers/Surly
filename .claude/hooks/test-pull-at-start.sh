#!/usr/bin/env bash
# Copyright (c) 2026 Stewart Rogers.
# Fault tests for the front door (Standards/Compatibility.md, rule 6): whatever goes wrong, it exits 0
# and answers, so the host starts and carries on. It works only in a temporary folder of its own, its
# off switch included. Run: bash .claude/hooks/test-pull-at-start.sh
hooks=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d) || exit 1
export LOCALAPPDATA="$work/local" AI_AGENT=test-host
mkdir -p "$work/hooks" "$work/project" "$work/empty"
bash_path=$(command -v bash)
failed=0

check() { # name, text the answer must hold ("" for silence)
  reply=$(cd "$work/project" && CLAUDE_PROJECT_DIR="$work/project" SURLY_HOOK_LIMIT=3 "$bash_path" "$work/hooks/pull-at-start.sh" 2>/dev/null)
  status=$?
  if [ "$status" -eq 0 ] && { { [ -z "$2" ] && [ -z "$reply" ]; } || { [ -n "$2" ] && [[ $reply == *"$2"* ]]; }; }; then
    echo "pass  $1"
  else
    echo "FAIL  $1 (exit $status): $reply"; failed=1
  fi
}
reset() { cp "$hooks/pull-at-start.sh" "$hooks/pull-tool.sh" "$work/hooks/"; rm -f "$LOCALAPPDATA/darkfactory/surly-pull-at-start.failures"; }
fake() { printf '%s\n' "$1" > "$work/hooks/pull-tool.sh"; }

reset; check "outside a repository it says nothing" ""
git init -q --bare "$work/remote.git"
git clone -q "$work/remote.git" "$work/clone" 2>/dev/null
git -C "$work/clone" -c user.name=t -c user.email=t@example.invalid -c commit.gpgsign=false commit -q --allow-empty -m one
git -C "$work/clone" push -q origin HEAD 2>/dev/null
rm -rf "$work/project"; mv "$work/clone" "$work/project"
reset; check "a good pull answers" "up to date"

reset; fake 'echo nonsense'; check "a garbage reply is replaced" "off line"
reset; fake 'exit 7'; check "a crash is answered" "exit 7"
reset; fake 'sleep 60'; check "a hang is stopped" "off line"
reset; rm "$work/hooks/pull-tool.sh"; check "a missing tool is answered" "is missing"
reset; PATH="$work/empty" check "no git is answered" "git is not installed"

reset; fake 'exit 1'
check "first failure" "failure 1 of 3"; check "second failure" "failure 2 of 3"; check "third failure" "failure 3 of 3"
check "then it stays off" "three times in a row"
fake 'exit 0'; check "a changed tool is tried again" ""

reset; mkdir -p "$LOCALAPPDATA/darkfactory"; : > "$LOCALAPPDATA/darkfactory/tools-off"; check "the off switch is honoured" "tools-off is set"
rm -f "$LOCALAPPDATA/darkfactory/tools-off"

rm -rf "${work:?}"
exit $failed
