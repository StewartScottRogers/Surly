<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-11-object-stores-and-registries

Verdict: accept with fixes

Checked with `git diff` of all 13 recipe folders. For each changed program, the removed lines were compared with the added lines after stripping the new `Async` suffix. The two sets match line for line, except for the `events-debug` removal in finding 2. No current program calls a local function by its old name. Every `async Task` local function now ends in `Async`. No `#:package` line, Surl or Curl API name (`SendAsync`, `ReadAsync`, `CallToolAsync`, `CurlClient`, `SurlServer` and the rest), MSTest use, string literal, argument or `Console` output changed. None of the recipe.yml files changed, so their expectations still hold. verify.py was not re-run.

## Findings

1. All 13 programs: the change is the `Async` suffix on the program's own asynchronous local functions and on their call sites, and nothing else. Examples: `StartHost` became `StartHostAsync`, `Curl` became `CurlAsync`, `Push`/`Pull`/`Build`/`Deploy` became `PushAsync`/`PullAsync`/`BuildAsync`/`DeployAsync`, and `Sync`/`Audit`/`Read`/`List` became `SyncAsync`/`AuditAsync`/`ReadAsync`/`ListAsync`. This follows the .NET naming convention and the skill's rule to name for intent. No local function now has the same name as a Surl or Curl API member it calls. Accepted.
2. s3-sync-a-folder-to-a-bucket-from-an-agent, `program.cs`: the `events-debug` case is removed (the `Sync()` call and the raw `StoreChangedEvents()` print). That was revision 0307, which the recipe's review.md records, not the reflow. No case in recipe.yml runs `events-debug`, so no verified output changes. `StoreChangedEventsAsync` stays because `CountStoredPutsAsync` uses it. Accepted.
3. s3-sync-a-folder-to-a-bucket-from-an-agent, `review.md`: finding 1 still used the old names `StoreChangedEvents` and `CountStoredPuts`. Fixed: it now says `StoreChangedEventsAsync` and `CountStoredPutsAsync`, the names in program.cs.
4. s3-sync-a-folder-to-a-bucket-from-an-agent, `recipe.adoc`: the diff here is prose from the 0307 revision (AWS, ETag, URL, XML and HTTPS spelled out on first use, a clause on `-sS`, the SigV4/HTTP/1.1 wording, why refusing is the default). It names no program function. In every recipe.adoc of the chapter, no renamed function appears in backticks or as a call. `Get` in s3-sync-a-folder-to-a-bucket-in-csharp is `HttpMethod.Get`, not a program function. No fix needed.
5. The renamed lines meet the skill. Types stay explicit where a method's result is assigned (`CurlCall`, `JsonElement`, `ObjectAnswer`, `PulledContent`), and guard clauses, booleans and interpolation are unchanged. No new nesting, ternaries or abbreviations. No fix needed.
