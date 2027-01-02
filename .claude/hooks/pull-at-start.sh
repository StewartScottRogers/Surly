#!/usr/bin/env bash
# Copyright (c) 2026 Stewart Rogers.
# The front door of the session-start pull (.claude/settings.json). It does as little as it can:
# it checks that the tool can run, runs it with a time limit, and answers politely when it cannot.
# The work is in pull-tool.sh. The rules are ohreallymedia's Standards/Compatibility.md; see README.md here.
# Only shell built-ins are used up to the git check, so it can still answer on a very bare machine.

# Messages hold no quotes, backslashes or line ends, so they need no JSON escaping.
answer() {
  printf '{"systemMessage":"%s","hookSpecificOutput":{"hookEventName":"SessionStart","additionalContext":"%s"}}\n' "$1" "$1"
  exit 0
}
offline() {
  answer "Surly's pull at start is off line: $1. Claude Code works as normal: run git pull --ff-only before other work. To turn the tool off, create the file darkfactory/tools-off in your local application data folder."
}

if [ -n "${LOCALAPPDATA:-}" ]; then factory="$LOCALAPPDATA/darkfactory"; else factory="$HOME/.local/share/darkfactory"; fi
[ -e "$factory/tools-off" ] && offline "the switch darkfactory/tools-off is set, which only the user may change"

case $0 in */*) here=${0%/*} ;; *) here=. ;; esac
tool="$here/pull-tool.sh"
command -v git >/dev/null 2>&1 || offline "git is not installed or not on PATH"
[ -f "$tool" ] || offline "pull-tool.sh is missing; restore it with git checkout -- .claude/hooks"

# After three failures in a row it stays off until the tool or the host changes, or someone deletes the count.
state="$factory/surly-pull-at-start.failures"
key="$(cksum < "$tool" 2>/dev/null) ${AI_AGENT:-unknown-host}"
count=0
if [ -f "$state" ]; then
  { IFS= read -r seenKey; IFS= read -r seenCount; } < "$state"
  [ "$seenKey" = "$key" ] && case $seenCount in [0-9]*) count=$seenCount ;; esac
fi
[ "$count" -ge 3 ] && offline "it failed three times in a row; delete darkfactory/surly-pull-at-start.failures to try again"

# The hook is given 60 seconds, so the tool is stopped well before that.
limit=${SURLY_HOOK_LIMIT:-45}
if command -v timeout >/dev/null 2>&1; then
  reply=$(timeout -k 5 "$limit" bash "$tool" 2>/dev/null); status=$?
else
  reply=$(bash "$tool" 2>/dev/null); status=$?
fi

# A good answer is nothing at all, or one line of the JSON that report() prints.
isGood=no
if [ "$status" -eq 0 ]; then
  case $reply in
    "") isGood=yes ;;
    *$'\n'*) ;;
    '{"systemMessage":"'*'"}}') isGood=yes ;;
  esac
fi

if [ "$isGood" = yes ]; then
  [ -f "$state" ] && rm -f "$state"
  [ -n "$reply" ] && printf '%s\n' "$reply"
  exit 0
fi

mkdir -p "$factory" 2>/dev/null && printf '%s\n%s\n' "$key" "$((count + 1))" > "$state" 2>/dev/null
offline "the pull failed (exit $status, failure $((count + 1)) of 3); update it with git pull"
