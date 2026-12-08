# Name the Task-returning local functions of part 6, logins and tokens end to end, with the Async suffix (17 recipes)
key: reflow-async-names-06-04-logins-and-tokens-end-to-end
kind: reflow
recipes: [http-exchange-a-password-for-a-token-from-an-agent, http-exchange-a-password-for-a-token-in-csharp, http-expire-a-token-mid-session-from-an-agent, http-expire-a-token-mid-session-in-csharp, http-expire-tokens-with-a-response-override, http-rotate-a-password-without-downtime-from-an-agent, http-rotate-a-password-without-downtime-in-csharp, http-rotate-a-proxy-account, http-stop-a-client-hammering-a-refused-login-from-an-agent, http-stop-a-client-hammering-a-refused-login-in-csharp, http-test-an-httpclient-app-against-surl, http-try-every-login-method-in-turn, imap-log-in-to-mail-with-a-token-from-an-agent, imap-log-in-to-mail-with-a-token-in-csharp, s3-refuse-a-request-from-a-skewed-clock, s3-sign-a-run-of-s3-requests-from-an-agent, s3-sign-a-run-of-s3-requests-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/04-logins-and-tokens-end-to-end`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 00:38 lane-1: started as author
- 2026-12-08 lane-1 (author): added the `Async` suffix to 84 Task- or ValueTask-returning local functions and methods in the 17 programs, and renamed every call to match, including the two passed as method groups (`ExpireTheTokenAfterItsLifetime` to `AddOverride` in http-expire-tokens-with-a-response-override, `RecordDelivery` in imap-log-in-to-mail-with-a-token-in-csharp). Among them: `StartHost` in each agent program, the short helpers `Curl`, `Tool`, `Get`, `Send`, `Read`, `Run`, `Put`, `Step`, `Fetch`, `LogIn`, `CallApi`, and the `Print...`, `Show...`, `WaitFor...`, `Fetch...` helpers. Names already ending in `Async` (`CallAsync`, `LoginAsync`, `SendAsync`, `LogInAsync`, `GetOrdersAsync`) stayed; no member call (`x.Name(`), `HttpMethod.Get`/`.Put`, Surl, Curl, .NET or MCP SDK name changed; the `// Run:` comment in token-mail.cs is not a call and stayed. The diff is 264 lines out, 264 in, each differing only by the added `Async`; no string literal or output changed. No `recipe.adoc` or `recipe.yml` names a renamed function, so neither changed. Gates against pins p31 (free memory 84 GB before verify): `lint.py` 0 findings; `verify.py` verified all 17; `build.py --only` for the 17 keys exited 0 (`.rel/build-0329.log`). `build.py` rewrote the 8 agent recipes' `mcp.json` with CRLF line endings and no change in content; they were restored with `git checkout`, so the diff is the `.cs` files alone. The untracked `verified.yml` files were written by `verify.py`. The fourth Acceptance box is left for the runner's fresh reviewer. No defaults taken. Nothing staged or committed.
- 2026-12-08 00:49 lane-1: verify 17 recipes: 17 verified
- 2026-12-08 00:50 lane-1: reflow review of 17 recipes: a separate reviewer run started
- 2026-12-08 00:52 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 00:52 lane-1: gates passed; done
