# Name the Task-returning local functions of part 4, proxies and tunnels, with the Async suffix (14 recipes)
key: reflow-async-names-04-08-proxies-and-tunnels
kind: reflow
recipes: [http-fail-a-proxy-tunnel-from-an-agent, http-fail-a-proxy-tunnel-in-csharp, http-require-a-proxy-login-from-an-agent, http-require-a-proxy-login-in-csharp, http-run-a-test-proxy-from-an-agent, http-run-a-test-proxy-in-csharp, https-run-an-https-proxy-from-an-agent, https-run-an-https-proxy-in-csharp, https-tunnel-through-a-proxy-from-an-agent, https-tunnel-through-a-proxy-in-csharp, socks5-relay-through-a-socks-proxy-from-an-agent, socks5-relay-through-a-socks-proxy-in-csharp, socks5-require-a-socks-login-from-an-agent, socks5-require-a-socks-login-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/08-proxies-and-tunnels`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 22:21 lane-2: started as author
- 2026-12-07 lane-2: added the `Async` suffix to 41 Task-returning local functions in the 14 programs, and renamed every call to match: 7 `StartHost` (one per agent program), `RunCurlTool`, `RunCurl`, `Transfer`, `TransferThroughProxy`, 7 `Fetch`/`FetchAndShow` and the rest of the `Show...`, `WaitFor...`, `Fetch...` helpers (`StartProxyWithoutCertificate` in https-run-an-https-proxy-in-csharp is `static`; it was renamed the same way). No name already ended in `Async`; no member call (`x.Name(`), Surl, Curl, .NET or MCP SDK name changed. The diff is 110 lines out, 110 in, each line differing only by the added `Async`; no string literal or output changed. No `recipe.adoc` or `recipe.yml` names these functions, so neither changed. Gates against pins p31 (free memory 74 GB before verify): `lint.py` found 0 findings; `verify.py` verified all 14; `build.py --only` for the 14 keys exited 0 (`.rel/build-0316.log`). `build.py` rewrote the 7 agent recipes' `mcp.json` with CRLF line endings and no change in content; they were restored with `git checkout` so the diff is the `.cs` files alone. The untracked `verified.yml` files were written by `verify.py`. The fourth Acceptance box is left for the runner's fresh reviewer. No defaults taken. Nothing staged or committed.
- 2026-12-07 22:37 lane-2: verify 14 recipes: 14 verified
- 2026-12-07 22:37 lane-2: reflow review of 14 recipes: a separate reviewer run started
- 2026-12-07 22:38 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 22:38 lane-2: gates passed; done
