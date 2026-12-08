# Name the Task-returning local functions of part 4, interoperability, with the Async suffix (2 recipes)
key: reflow-async-names-04-04-interoperability
kind: reflow
recipes: [sftp-offer-a-single-cipher-from-an-agent, sftp-offer-a-single-cipher-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/04-advanced/chapters/04-interoperability`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 21:52 lane-1: started as author
- 2026-12-07 lane-1 (author): renamed 4 Task-returning local functions to the Async suffix, declarations and calls only: in sftp-offer-a-single-cipher-from-an-agent/offer.cs StartHostAsync, FetchFileAsync, BytesTheServerSentAsync; in sftp-offer-a-single-cipher-in-csharp/offer.cs FetchFileAsAliceAsync; 9 lines changed. Neither recipe.adoc names a local function, so none changed; recipe.yml unchanged. Gates: lint.py 0 findings; verify.py both verified (.rel/verify-0313.log); build.py --only both keys exit 0 (.rel/build-0313.log). The fourth Acceptance box is left for the runner's fresh reviewer. No defaults taken. Nothing staged or committed.
- 2026-12-07 21:55 lane-1: verify 2 recipes: 2 verified
- 2026-12-07 21:55 lane-1: reflow review of 2 recipes: a separate reviewer run started
- 2026-12-07 21:56 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 21:56 lane-1: gates passed; done
