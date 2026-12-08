# Name the Task-returning local functions of part 5, object stores, with the Async suffix (16 recipes)
key: reflow-async-names-05-01-object-stores
kind: reflow
recipes: [az-list-a-container-from-an-agent, az-list-a-container-in-csharp, gs-sign-with-an-hmac-key-from-an-agent, gs-sign-with-an-hmac-key-in-csharp, oci-list-tags-with-a-registry-token-from-an-agent, oci-list-tags-with-a-registry-token-in-csharp, s3-list-a-bucket-from-an-agent, s3-list-a-bucket-in-csharp, s3-map-a-bucket-to-a-folder-from-an-agent, s3-map-a-bucket-to-a-folder-in-csharp, s3-serve-a-plain-http-endpoint-from-an-agent, s3-serve-a-plain-http-endpoint-in-csharp, s3-tell-the-refusals-apart-from-an-agent, s3-tell-the-refusals-apart-in-csharp, s3-upload-a-large-object-in-parts-from-an-agent, s3-upload-a-large-object-in-parts-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/01-object-stores`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 22:46 lane-1: started as author
- 2026-12-07 lane-1: done. Renamed 70 Task-returning local functions to the Async suffix across the 16 programs (StartHost, StartBlobServer/StartBucketServer/StartStorageServer/StartRegistry/StartPlainHttpServer, Fetch, Send, Get, the Show*/List* helpers, RequestAToken, UploadInParts, Abort, and the upload agent's own local `Curl` helper, now `CurlAsync`); declarations and calls only, 282 lines in 16 .cs files. No recipe.adoc or review.md named a renamed function, so no prose changed; recipe.yml unchanged. verify.py rewrote the eight mcp.json fixtures with CRLF endings only (empty diff with --ignore-cr-at-eol). Gates: lint.py 16 keys 0 findings; verify.py -j 2 16 keys all verified (pins .rel/p31, log .rel/verify-0319.log); build.py --only each key exit 0 (.rel/build-0319.log); fresh reviewer wrote Factory/Reviews/reflow-async-names-05-01-object-stores.md, verdict accept, no fixes. No default taken. Nothing staged or committed.
- 2026-12-07 23:00 lane-1: verify 16 recipes: 16 verified
- 2026-12-07 23:00 lane-1: reflow review of 16 recipes: a separate reviewer run started
- 2026-12-07 23:01 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 23:01 lane-1: gates passed; done
