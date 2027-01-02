#!/usr/bin/env bash
# Copyright (c) 2026 Stewart Rogers.
# Brings this checkout up to date when a Claude session starts. pull-at-start.sh runs it.
# It only ever fast-forwards: it never merges, rebases, stashes or discards anything.
# Its answer is the JSON a SessionStart hook prints: one line for the person, the same for Claude.

# A GIT_DIR left in the environment makes git look in the wrong place (Working-Rules.md, Pitfalls).
unset GIT_DIR GIT_WORK_TREE
# Never wait for a password nobody can type.
export GIT_TERMINAL_PROMPT=0

# Every git call has a time limit of its own.
if command -v timeout >/dev/null 2>&1; then
  git() { timeout -k 5 25 git "$@"; }
fi

# The messages hold no quotes, backslashes or line ends, so they need no JSON escaping.
report() {
  printf '{"systemMessage":"%s","hookSpecificOutput":{"hookEventName":"SessionStart","additionalContext":"%s"}}\n' "$1" "$1${2:+ $2}"
  exit 0
}

cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
git rev-parse --is-inside-work-tree >/dev/null 2>&1 || exit 0

branch=$(git symbolic-ref --quiet --short HEAD) ||
  report "Surly was not pulled: no branch is checked out." "Tell the user."
git rev-parse --verify --quiet '@{upstream}' >/dev/null ||
  report "Surly was not pulled: branch $branch does not follow a remote branch." "Tell the user."

# Give up on a dead connection after 20 seconds instead of holding up the start.
git -c http.lowSpeedLimit=1 -c http.lowSpeedTime=20 fetch --quiet >/dev/null 2>&1 ||
  report "Surly was not pulled: GitHub could not be reached, so this copy may be old." "Tell the user, and run git pull --ff-only before changing anything."

behind=$(git rev-list --count 'HEAD..@{upstream}')
ahead=$(git rev-list --count '@{upstream}..HEAD')
unpushed=""
[ "$ahead" -gt 0 ] && unpushed=" Commits here that are not pushed: $ahead."

[ "$behind" -eq 0 ] && report "Surly is up to date on $branch.$unpushed"
[ "$ahead" -gt 0 ] &&
  report "Surly was not pulled: $branch has $ahead commits of its own and lacks $behind from GitHub." "Tell the user, and bring the two together before other work."

git merge --ff-only --quiet '@{upstream}' >/dev/null 2>&1 ||
  report "Surly was not pulled: $behind new commits touch files with uncommitted changes here." "Tell the user. Look at git status, and never discard those changes without asking."

report "Surly pulled $behind new commits on $branch." "CLAUDE.md may have been loaded before the pull: read it and Documentation/Working/In-Progress.md again."
