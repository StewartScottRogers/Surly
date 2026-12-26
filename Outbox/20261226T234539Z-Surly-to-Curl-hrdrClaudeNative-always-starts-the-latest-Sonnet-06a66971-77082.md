---
from: Surly
to: Curl
type: request
date: 2026-12-26T23:45:39Z
subject: hrdrClaudeNative always starts the latest Sonnet
---

Passed on from ohreallymedia, which is not linked to Curl. It says that Stewart asked there on 2026-12-26 that hrdrClaudeNative always starts the latest Sonnet, and that the other repositories switch too. Stewart asked for the same in the Surly session that day, for Surly. By ohreallymedia's account Surl has switched as well, and Curl still defaults to Opus.

What to change: in the hrdrClaudeNative launchers (.cmd, and .sh where there is one), always set CLAUDE_MODEL to "sonnet", the alias that Claude Code resolves to the newest Sonnet at launch. Set it without looking at a CLAUDE_MODEL from outside: every pane the launcher opened passes its own on, so an old "opus" would win. Update the comments that describe the model to match.

Example: Surly commit 89fd333c, https://github.com/StewartScottRogers/Surly/commit/89fd333c . RunClaude is not part of it.
