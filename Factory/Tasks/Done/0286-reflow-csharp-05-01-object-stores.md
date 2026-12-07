# Reflow the C# of part 5, object stores, for readability (16 recipes)
key: reflow-csharp-05-01-object-stores
kind: reflow
recipes: [az-list-a-container-from-an-agent, az-list-a-container-in-csharp, gs-sign-with-an-hmac-key-from-an-agent, gs-sign-with-an-hmac-key-in-csharp, oci-list-tags-with-a-registry-token-from-an-agent, oci-list-tags-with-a-registry-token-in-csharp, s3-list-a-bucket-from-an-agent, s3-list-a-bucket-in-csharp, s3-map-a-bucket-to-a-folder-from-an-agent, s3-map-a-bucket-to-a-folder-in-csharp, s3-serve-a-plain-http-endpoint-from-an-agent, s3-serve-a-plain-http-endpoint-in-csharp, s3-tell-the-refusals-apart-from-an-agent, s3-tell-the-refusals-apart-in-csharp, s3-upload-a-large-object-in-parts-from-an-agent, s3-upload-a-large-object-in-parts-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/05-new-protocols/chapters/01-object-stores`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 06:34 lane-2: started as author
- 2026-12-07 lane-2: done as author. Rewrote all 16 programs under human-readable-csharp: domain names (listingServer, serverWithoutListings, anonymousServer, readOnlyServer, writableServer, strictServer, trustTheServerCertificate, scenario, objectKey, uploadId, thisFolder), booleans as questions (allowsListings, allowsUploads, isUpload, isAnonymous, isStored, isAccepted, isMissing), helper methods (StartHost for both MCP hosts, StartBlobServer/StartBucketServer/StartStorageServer/StartPlainHttpServer/StartRegistry, ShowWhatTheServerAnswers, ShowWhatIsStored, ShowTheJudgedLogins, ShowTheStoredFiles, ShowThatAMissingFolderStopsTheStart, StartTheUpload, PutTheParts, CompleteTheUpload, AbortTheUpload), the oci case switch statements as a switch expression over named methods, the agent oci tuple as a RegistryAnswer record, nested ternaries split into guard clauses, one-operation-per-line LINQ, expression-bodied lambdas as named local functions. Output, exit codes, command-line arguments, #:package lines and Surl/Curl/MCP names unchanged; no recipe.adoc named a renamed identifier, so none changed. Gates: lint.py 0 findings; verify.py all 16 `verified` (.rel/verify-0286.log, pins .rel/p29); build.py --only each key rendered (.rel/build-0286.log). Free memory 83 GB before verify. Fresh reviewer not run by this lane: the runner starts it (as for 0285), so that part of the gates box is left unticked. No defaults taken. Nothing staged or committed.
- 2026-12-07 06:59 lane-2: verify 16 recipes: 16 verified
- 2026-12-07 06:59 lane-2: reflow review of 16 recipes: a separate reviewer run started
- 2026-12-07 07:01 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-07 07:01 lane-2: gates passed; done
