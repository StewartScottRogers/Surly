# Remove the untested events-debug case from s3-sync-a-folder-to-a-bucket-from-an-agent
key: revise-s3-sync-a-folder-to-a-bucket-from-an-agent-drop-events-debug
kind: revision
recipe: s3-sync-a-folder-to-a-bucket-from-an-agent
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0303 on 2026-12-07: "remove it". `program.cs` has a `case "events-debug"` that prints surl-mcp's raw store events; no case in recipe.yml runs it and the program's header does not list it, yet the book prints it in the Solution. Every line the book prints must be verified.
## Acceptance
- [ ] The `events-debug` case, and any code only it uses, is gone from `program.cs`; nothing else changes
- [ ] `recipe.adoc` no longer mentions it, if it did
- [ ] C# changes follow the human-readable-csharp skill
- [ ] lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0303.
