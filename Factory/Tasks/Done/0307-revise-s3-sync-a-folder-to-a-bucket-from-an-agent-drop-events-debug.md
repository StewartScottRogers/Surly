# Remove the untested events-debug case from s3-sync-a-folder-to-a-bucket-from-an-agent
key: revise-s3-sync-a-folder-to-a-bucket-from-an-agent-drop-events-debug
kind: revision
recipe: s3-sync-a-folder-to-a-bucket-from-an-agent
depends: []
status: done
## Why
The author answered Decisions-Inbox 0303 on 2026-12-07: "remove it". `program.cs` has a `case "events-debug"` that prints surl-mcp's raw store events; no case in recipe.yml runs it and the program's header does not list it, yet the book prints it in the Solution. Every line the book prints must be verified.
## Acceptance
- [x] The `events-debug` case, and any code only it uses, is gone from `program.cs`; nothing else changes
- [x] `recipe.adoc` no longer mentions it, if it did
- [x] C# changes follow the human-readable-csharp skill
- [ ] lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0303.
- 2026-12-07 20:38 lane-1: started as author
- 2026-12-07 lane-1 (author): removed `case "events-debug"` (4 lines) from program.cs; `StoreChangedEvents` stays, `CountStoredPuts` uses it; nothing else changed. recipe.adoc never mentioned the case; the regenerated .generated/solution.adoc no longer prints it. Deletion only, so the human-readable-csharp skill has nothing new to check. Gates with pins .rel/p31 (Surl v0.1.18, Curl v0.4.0-preview.15): `lint.py <key>` 0 findings; `verify.py <key>` verified; `build.py --only <key>` clean. mcp.json shows as modified by line endings only (rewritten by verify/build). Last box left for the runner's fresh review. No defaults taken.
- 2026-12-07 20:42 lane-1: verify s3-sync-a-folder-to-a-bucket-from-an-agent: exit 0: s3-sync-a-folder-to-a-bucket-from-an-agent: verified
- 2026-12-07 20:42 lane-1: review of s3-sync-a-folder-to-a-bucket-from-an-agent: a separate reviewer run started
- 2026-12-07 20:43 lane-1: review of s3-sync-a-folder-to-a-bucket-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-07 20:43 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-07 20:44 lane-1: verify s3-sync-a-folder-to-a-bucket-from-an-agent: exit 0: s3-sync-a-folder-to-a-bucket-from-an-agent: verified
- 2026-12-07 20:44 lane-1: gates passed; done
