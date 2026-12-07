# Reflow the C# of part 2, keeping mailboxes in order, for readability (14 recipes)
key: reflow-csharp-02-09-keeping-mailboxes-in-order
kind: reflow
recipes: [imap-check-unread-counts-from-an-agent, imap-check-unread-counts-in-csharp, imap-fetch-only-new-messages-from-an-agent, imap-fetch-only-new-messages-in-csharp, imap-file-mail-into-a-folder-from-an-agent, imap-file-mail-into-a-folder-in-csharp, imap-rename-and-delete-a-folder-from-an-agent, imap-rename-and-delete-a-folder-in-csharp, imap-search-by-sender-and-date-from-an-agent, imap-search-by-sender-and-date-in-csharp, pop3-drain-a-maildrop-from-an-agent, pop3-drain-a-maildrop-in-csharp, pop3-peek-at-headers-with-top-from-an-agent, pop3-peek-at-headers-with-top-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/09-keeping-mailboxes-in-order`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 22:11 lane-2: started as author
- 2026-12-07 00:20 lane-2: done as author. Rewrote all 14 programs under the human-readable-csharp skill: named types instead of `var` where a method call hides them (`SurlServer`, `IReadOnlyList<SurlMailboxInfo>`, `SurlMessagePage`), shared helpers named for the task (`StartHostAsync`, `RunCurlAsync`, `ReadCurlOutputAsync`, `SeedOrderAsync`, `ReportCountsAsync`, `DrainAsync`, `WaitForEndOfSessionAsync`), each case in a method of its own, LINQ one step per line, `Ann`/`who` as `OwnerCredentials`, the drain agent's `Reply(Exit, Out, Err)` as `CurlRun(ExitCode, StandardOutput, StandardError)`. Curl argument order kept (`-s -S`, and `-S -s` in the drain agent), as were every wait bound, output line and exit code. `recipe.yml` unchanged; no `recipe.adoc` named a renamed identifier (checked with and without backticks), so none changed. Gates: `lint.py <14 keys>` 0 findings; `verify.py -j 4 <14 keys>` all 14 verified (2.5 min); `build.py --only` all 14 rendered; fresh reviewer: `Factory/Reviews/reflow-csharp-02-09-keeping-mailboxes-in-order.md`, verdict accept, no fixes. Nothing staged or committed.
- 2026-12-07 lane-2: environment, default taken: run verify with `UseAppHost=false`. On this machine any newly built .exe launcher hangs on start and cannot be killed (the program's own `dotnet <dll>` runs in 0.4 s; a one-line hello.exe hangs too), so verify's `dotnet run --no-build` timed out on every case, both before and after the rewrite. That variable makes `dotnet run` start the DLL through `dotnet` and does not change the programs. The hung processes are left running (taskkill refused): seven `dotnet run` from the first verify, diag.exe and hello.exe in %TEMP%. Question appended to `Factory/Decisions-Inbox.md`.
- 2026-12-07 00:14 lane-2: verify 14 recipes: 14 verified
- 2026-12-07 00:14 lane-2: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-07 00:23 lane-2: failed: gate reflow_review_lane: the reviewer exited 1: API Error: 529 Overloaded. This is a server-side issue, usually temporary — try again in a moment. If it persists, check https://status.claude.com. Warning: this sign-in ends between 2026-12-08 and 2026-12-11 (in 1 day at the earliest). Renewing it does not move those dates. Run claude auth login before then, or use claude setup-token for unattended jobs. 
- 2026-12-07 00:23 lane-1: started as author
- 2026-12-07 00:40 lane-1: retry as author after the reviewer gate failed on a server error (529 Overloaded), not on the work. Lane-2's rewrite left as it stands; no program changed. Gates run again: `lint.py <14 keys>` 0 findings; `build.py --only` all 14 rendered; `verify.py -j 4 <14 keys>` with `UseAppHost=false` (the same default as lane-2's, already in the inbox) all 14 verified; `recipe.yml` unchanged. `Factory/Reviews/reflow-csharp-02-09-keeping-mailboxes-in-order.md` (verdict accept) is still in place; the runner's fresh reviewer run is to be repeated. Nothing staged or committed.
- 2026-12-07 00:30 lane-1: verify 14 recipes: 14 verified
- 2026-12-07 00:30 lane-1: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-07 00:36 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 00:36 lane-1: gates passed; done
