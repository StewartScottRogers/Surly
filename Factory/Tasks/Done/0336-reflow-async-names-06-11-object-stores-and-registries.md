# Name the Task-returning local functions of part 6, object stores and registries, with the Async suffix (13 recipes)
key: reflow-async-names-06-11-object-stores-and-registries
kind: reflow
recipes: [az-test-an-azure-upload-locally-from-an-agent, az-test-an-azure-upload-locally-in-csharp, gs-read-a-gcs-object-as-a-file-from-an-agent, gs-read-a-gcs-object-as-a-file-in-csharp, oci-check-a-pushed-image-manifest, oci-check-an-image-landed, oci-push-and-pull-through-a-test-registry-from-an-agent, oci-push-and-pull-through-a-test-registry-in-csharp, s3-resume-a-ranged-download-from-an-agent, s3-resume-a-ranged-download-in-csharp, s3-sync-a-folder-to-a-bucket-from-an-agent, s3-sync-a-folder-to-a-bucket-in-csharp, s3-test-an-aws-sdk-client-locally]
depends: [revise-s3-sync-a-folder-to-a-bucket-from-an-agent-drop-events-debug]
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/11-object-stores-and-registries`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 02:18 lane-2: started as author
- 2026-12-08 lane-2 (author): renamed every Task-returning local function and method in the 13 programs (about 175 renames, e.g. `StartHost`→`StartHostAsync`, `Curl`→`CurlAsync`, `List`→`ListAsync`, `Get`/`Put`→`GetAsync`/`PutAsync`), with every call site and the one method-group reference (`DescribeRefusalAsync(ListNamesAsync)`, s3-sync-a-folder-to-a-bucket-in-csharp). A word diff of every `*.cs` shows only `X`→`XAsync` tokens. The exception is s3-sync-a-folder-to-a-bucket-from-an-agent/program.cs, which also carries task 0307's uncommitted removal of the `events-debug` case. That revision is done and was not touched here. Not renamed: names already ending in Async (the `AzureBlobCaller` methods) and `DescribeRefusal(CurlCall)` in the from-an-agent sync program, which returns `string`. recipe.adoc: no change needed. The only matches for renamed names were `Curl.Api`, `HttpMethod.Get`/`Put` and "List Blobs", none of them a function. recipe.yml: unchanged. Gates: lint.py on the 13 keys gives 0 findings. verify.py -j 3 (.rel/verify-0336.log) gave 12 verified and 1 broken: s3-sync-a-folder-to-a-bucket-in-csharp failed CS0103 on the missed method group. After the fix, verify.py on that key gives verified (.rel/verify-0336-b.log). Result: all 13 verified. build.py --only on the 13 keys is clean (.rel/build-0336.log). The verify run rewrote six mcp.json files in line endings only: git diff --numstat shows no content change. The operator may restore them. The reviewer box is left for the runner's reviewer run. Defaults taken: none. Nothing staged or committed.
- 2026-12-08 02:26 lane-2: verify 13 recipes: 13 verified
- 2026-12-08 02:26 lane-2: reflow review of 13 recipes: a separate reviewer run started
- 2026-12-08 02:28 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-08 02:31 lane-2: verify 13 recipes: 13 verified
- 2026-12-08 02:31 lane-2: gates passed; done
