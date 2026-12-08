# Name the Task-returning local functions of part 6, proxies certificates and host keys, with the Async suffix (9 recipes)
key: reflow-async-names-06-13-proxies-certificates-and-host-keys
kind: reflow
recipes: [http-prove-a-client-uses-its-proxy-from-an-agent, http-prove-a-client-uses-its-proxy-in-csharp, http-record-what-a-proxy-passed-on, https-trust-a-test-ca-end-to-end-from-an-agent, https-trust-a-test-ca-end-to-end-in-csharp, sftp-keep-a-pinned-host-key-across-restarts-from-an-agent, sftp-keep-a-pinned-host-key-across-restarts-in-csharp, socks5-reach-test-services-through-socks-from-an-agent, socks5-reach-test-services-through-socks-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/13-proxies-certificates-and-host-keys`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 02:31 lane-1: started as author
- 2026-12-08 lane-1 (author): renamed 37 declarations (and every call) of the programs' own Task-returning local functions to end in Async across the 9 recipes' *.cs files, e.g. StartHost→StartHostAsync, Curl→CurlAsync, Fetch→FetchAsync, StartAndFetch→StartAndFetchAsync. No recipe.adoc, recipe.yml or review.md named a renamed function, so none changed. RequestHeadsReceivedBy in http-prove-a-client-uses-its-proxy-in-csharp is synchronous and kept its name. Gates: lint.py 9 keys 0 findings; verify.py 9/9 verified (p31 pins: Surl v0.1.18, Curl v0.4.0-preview.15; .rel/verify-0337.log); build.py --only each key clean (.rel/build-0337.log); fresh reviewer verdict accept, no fixes (Factory/Reviews/reflow-async-names-06-13-proxies-certificates-and-host-keys.md). No defaults taken. Nothing staged or committed.
- 2026-12-08 02:38 lane-1: verify 9 recipes: 9 verified
- 2026-12-08 02:38 lane-1: reflow review of 9 recipes: a separate reviewer run started
- 2026-12-08 02:38 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 02:38 lane-1: gates passed; done
