# Name the Task-returning local functions of part 4, proxies and tunnels, with the Async suffix (14 recipes)
key: reflow-async-names-04-08-proxies-and-tunnels
kind: reflow
recipes: [http-fail-a-proxy-tunnel-from-an-agent, http-fail-a-proxy-tunnel-in-csharp, http-require-a-proxy-login-from-an-agent, http-require-a-proxy-login-in-csharp, http-run-a-test-proxy-from-an-agent, http-run-a-test-proxy-in-csharp, https-run-an-https-proxy-from-an-agent, https-run-an-https-proxy-in-csharp, https-tunnel-through-a-proxy-from-an-agent, https-tunnel-through-a-proxy-in-csharp, socks5-relay-through-a-socks-proxy-from-an-agent, socks5-relay-through-a-socks-proxy-in-csharp, socks5-require-a-socks-login-from-an-agent, socks5-require-a-socks-login-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/08-proxies-and-tunnels`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
