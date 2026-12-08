# Name the Task-returning local functions of part 6, object stores and registries, with the Async suffix (13 recipes)
key: reflow-async-names-06-11-object-stores-and-registries
kind: reflow
recipes: [az-test-an-azure-upload-locally-from-an-agent, az-test-an-azure-upload-locally-in-csharp, gs-read-a-gcs-object-as-a-file-from-an-agent, gs-read-a-gcs-object-as-a-file-in-csharp, oci-check-a-pushed-image-manifest, oci-check-an-image-landed, oci-push-and-pull-through-a-test-registry-from-an-agent, oci-push-and-pull-through-a-test-registry-in-csharp, s3-resume-a-ranged-download-from-an-agent, s3-resume-a-ranged-download-in-csharp, s3-sync-a-folder-to-a-bucket-from-an-agent, s3-sync-a-folder-to-a-bucket-in-csharp, s3-test-an-aws-sdk-client-locally]
depends: [revise-s3-sync-a-folder-to-a-bucket-from-an-agent-drop-events-debug]
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/11-object-stores-and-registries`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
