# Name the Task-returning local functions of part 5, object stores, with the Async suffix (16 recipes)
key: reflow-async-names-05-01-object-stores
kind: reflow
recipes: [az-list-a-container-from-an-agent, az-list-a-container-in-csharp, gs-sign-with-an-hmac-key-from-an-agent, gs-sign-with-an-hmac-key-in-csharp, oci-list-tags-with-a-registry-token-from-an-agent, oci-list-tags-with-a-registry-token-in-csharp, s3-list-a-bucket-from-an-agent, s3-list-a-bucket-in-csharp, s3-map-a-bucket-to-a-folder-from-an-agent, s3-map-a-bucket-to-a-folder-in-csharp, s3-serve-a-plain-http-endpoint-from-an-agent, s3-serve-a-plain-http-endpoint-in-csharp, s3-tell-the-refusals-apart-from-an-agent, s3-tell-the-refusals-apart-in-csharp, s3-upload-a-large-object-in-parts-from-an-agent, s3-upload-a-large-object-in-parts-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/01-object-stores`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
