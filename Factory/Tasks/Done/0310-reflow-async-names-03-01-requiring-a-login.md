# Name the Task-returning local functions of part 3, requiring a login, with the Async suffix (6 recipes)
key: reflow-async-names-03-01-requiring-a-login
kind: reflow
recipes: [http-accept-basic-only-over-https-from-an-agent, http-accept-basic-only-over-https-in-csharp, http-lock-out-one-account-from-an-agent, http-lock-out-one-account-in-csharp, http-sign-requests-with-aws-sigv4-from-an-agent, http-sign-requests-with-aws-sigv4-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/03-secure-servers/chapters/01-requiring-a-login`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 21:21 lane-2: started as author
- 2026-12-07 21:40 lane-2 (author): renamed every Task-returning local function of the 6 programs to end in `Async`, with every call (28 declarations: for example `StartHost`→`StartHostAsync`, `ShowLoginAttempt`→`ShowLoginAttemptAsync`, `Status`→`StatusAsync`, `Events`→`EventsAsync`, `Fetch`→`FetchAsync`, `Curl`→`CurlAsync`, `Send`→`SendAsync`, `SendAndRead`→`SendAndReadAsync`). Renames matched only a bare name followed by `(`, so `client.SendAsync`, `Curl.Api` and MCP SDK names were untouched. No ValueTask or Func<Task> helpers. Diff 111 lines out, 111 in, all renames; no `recipe.yml` changed. `recipe.adoc` changed in one place: http-accept-basic-only-over-https-in-csharp names `ShowLoginAttemptAsync`. Gates against `.rel/p31` (Surl v0.1.18, Curl v0.4.0-preview.15) on Windows, 70 GB free before verify: `lint.py <keys>` 0 findings; `verify.py <keys>` 6 of 6 verified; `build.py --only` each key rendered (`--only` takes one key, so it ran six times). Fresh reviewer: `Factory/Reviews/reflow-async-names-03-01-requiring-a-login.md`, verdict accept, no files changed. Its nits are not blocking: the program's own `SendAsync` in sigv4-in-csharp now shares a name with `client.SendAsync` (the rule requires the name); `StatusAsync`/`EventsAsync` are nouns, as before this task. The build rewrote the agent recipes' `mcp.json` with Windows line endings, with no content change. The untracked `verified.yml` files in this chapter predate this run. No default taken. Nothing staged or committed.
- 2026-12-07 21:30 lane-2: verify 6 recipes: 6 verified
- 2026-12-07 21:30 lane-2: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-07 21:31 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 21:31 lane-2: gates passed; done
