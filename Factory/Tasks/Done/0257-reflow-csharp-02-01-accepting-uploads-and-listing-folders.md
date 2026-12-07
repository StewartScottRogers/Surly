# Reflow the C# of part 2, accepting uploads and listing folders, for readability (6 recipes)
key: reflow-csharp-02-01-accepting-uploads-and-listing-folders
kind: reflow
recipes: [http-create-and-replace-a-file-from-an-agent, http-create-and-replace-a-file-in-csharp, http-upload-several-files-at-once-from-an-agent, http-upload-several-files-at-once-in-csharp, tftp-upload-a-file-from-an-agent, tftp-upload-a-file-in-csharp]
depends: []
status: done
## Why
The author approved (2026-12-06) rewriting all of the book's C# under the human-readable-csharp skill: code that reads like clear prose, optimised for a human reader over brevity, with behaviour and output unchanged. ADR-0022. Chapter `parts/02-working-servers/chapters/01-accepting-uploads-and-listing-folders`.
## Acceptance
- [x] Load the human-readable-csharp skill (`~/.claude/skills/human-readable-csharp/SKILL.md`) and rewrite every C# program (`*.cs`) of the recipes listed in `recipes:` under it: domain names, booleans as questions, `var` only where the type shows on the right, guard clauses first, nesting no deeper than two levels, short single-purpose methods, pattern matching and one-operation-per-line LINQ where they read better, no nested ternaries or dense one-liners, comments only for why
- [x] Behaviour unchanged: every program does and prints exactly what it did, so every case of every listed recipe still passes; `recipe.yml` is not changed
- [x] Unchanged: `#:package`, `#:sdk` and `#:project` lines, Surl and Curl API names (types, members, MCP tool names), MSTest (never xUnit), command-line arguments, file names, the copyright line
- [x] `recipe.adoc` updated wherever it names something the program now calls differently (a variable, method or class of the recipe's own), and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-06 operator: filed from the author's approval of the C# reflow (ADR-0022).
- 2026-12-06 17:46 lane-2: started as author
- 2026-12-06 lane-2 (author): rewrote the six programs (`program.cs` ×4, `upload.cs` ×2) under human-readable-csharp: domain names (`caseName`, `serverUrl`, `curlArguments`), booleans as questions, explicit types, named helpers with guard clauses (`DescribeStatusAndBody`, `ReadStoredFileAsync`, `WaitForErrorPacketAsync`), one-operation-per-line LINQ, the TFTP scenario switches as switch expressions over named methods, and an `UploadAnswer` record in upload-several-in-csharp whose `WasStored` (201 or 204) replaces the old string search for the exit code. `recipe.adoc` of http-upload-several-files-at-once-in-csharp: `batch.Select(Put)` → `batch.Select(PutAsync)`; no other prose names a renamed identifier. recipe.yml untouched. Gates (pins p28: Surl v0.1.16, Curl v0.4.0-preview.13, win-x64): lint 0 findings; verify all six `verified`; build --only each key clean. Fresh reviewer: `Factory/Reviews/reflow-csharp-02-01-accepting-uploads-and-listing-folders.md`, verdict accept with fixes (one rename, `UploadAndShowNothingReadAsync` → `UploadAndShowReadRefusedAsync`; reviewer reran lint, verify and build: all pass). The three from-an-agent `mcp.json` files show as modified by line endings only, rewritten by build.py; left as they are. No default taken. Nothing staged or committed.
- 2026-12-06 17:58 lane-2: verify 6 recipes: 6 verified
- 2026-12-06 17:58 lane-2: reflow review of 6 recipes: a separate reviewer run started
- 2026-12-06 18:01 lane-2: reflow review written; the reviewer changed 1 recipe(s)
- 2026-12-06 18:02 lane-2: verify 6 recipes: 6 verified
- 2026-12-06 18:02 lane-2: gates passed; done
