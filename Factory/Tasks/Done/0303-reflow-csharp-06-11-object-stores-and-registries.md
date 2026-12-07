# Reflow the C# of part 6, object stores and registries, for readability (13 recipes)
key: reflow-csharp-06-11-object-stores-and-registries
kind: reflow
recipes: [az-test-an-azure-upload-locally-from-an-agent, az-test-an-azure-upload-locally-in-csharp, gs-read-a-gcs-object-as-a-file-from-an-agent, gs-read-a-gcs-object-as-a-file-in-csharp, oci-check-a-pushed-image-manifest, oci-check-an-image-landed, oci-push-and-pull-through-a-test-registry-from-an-agent, oci-push-and-pull-through-a-test-registry-in-csharp, s3-resume-a-ranged-download-from-an-agent, s3-resume-a-ranged-download-in-csharp, s3-sync-a-folder-to-a-bucket-from-an-agent, s3-sync-a-folder-to-a-bucket-in-csharp, s3-test-an-aws-sdk-client-locally]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/06-scenarios/chapters/11-object-stores-and-registries`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-07 12:33 lane-1: started as author
- 2026-12-07 lane-1 author: rewrote the 13 programs under the human-readable-csharp skill: domain names (`scenario` for `which`, `thisFolder`, `trustTheServerCertificate`, `routeToTheServer`), one `StartHost` for the two MCP hosts, one method per case, guard clauses, small records (`CurlCall`, `ObjectAnswer`, `ListedObject`, `ImageBlob`, `PulledContent`) for the old tuples, one operation per line in LINQ, no nested ternaries. No recipe.yml, recipe.adoc, `#:package` line, API or tool name, argument or file name changed; no recipe.adoc names a renamed local. Gates: `lint.py` on the 13 keys, 0 findings; `verify.py` on each key against .rel/p29 (Surl 0.1.17, Curl 0.4.0-preview.13), all 13 `verified` on windows (2026-12-07); `build.py --only` the 13 keys, rendered. Fresh reviewer: `Factory/Reviews/reflow-csharp-06-11-object-stores-and-registries.md`, verdict accept, nits only, left alone so the verification stays valid. Default taken (a decision not in the table, the most reasonable reading): s3-sync-a-folder-to-a-bucket-from-an-agent keeps its `events-debug` case, which no case in recipe.yml runs and the header does not list, because the task forbids a behaviour change; inboxed. Nothing staged or committed.
- 2026-12-07 12:47 lane-1: verify 13 recipes: 13 verified
- 2026-12-07 12:47 lane-1: reflow review of 13 recipes: a separate reviewer run started
- 2026-12-07 12:52 lane-1: reflow review written; the reviewer changed 5 recipe(s)
- 2026-12-07 12:55 lane-1: verify 13 recipes: 13 verified
- 2026-12-07 12:55 lane-1: gates passed; done
