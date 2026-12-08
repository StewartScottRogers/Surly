# Name the Task-returning local functions of part 5, reading back what clients left, with the Async suffix (7 recipes)
key: reflow-async-names-05-07-reading-back-what-clients-left
kind: reflow
recipes: [amqp-browse-a-queue-from-an-agent, amqp-check-what-a-queue-holds-in-process, grpc-diagnose-a-failing-call-from-an-agent, kafka-read-a-topic-log-from-an-agent, mqtt5-check-a-retained-message-from-an-agent, redis-list-keys-by-pattern-from-an-agent, s3-check-what-an-upload-stored-from-an-agent]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/05-new-protocols/chapters/07-reading-back-what-clients-left`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [x] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-07 23:57 lane-1: started as author
- 2026-12-08 lane-1: done. 42 Task-returning local functions renamed with the Async suffix across the seven programs (StartHost, RunCurl, BrowseJobs, ReadLog, ListKeys, Upload, WaitForWrite and others), including the expression-bodied BrowseJobs (amqp in-process) and SeedRetainedText/SeedRetainedBytes (mqtt5), with every call site; only the .cs files changed. No recipe.adoc names a renamed function (the only textual hit, "S3 Upload" in the s3 title, is prose and was left), so no prose changed; recipe.yml untouched. lint.py on the 7 keys: 0 findings. verify.py on the 7 keys against pins .rel/p31 (Surl v0.1.18, Curl v0.4.0-preview.15): all 7 verified (.rel/verify-0325.log). build.py --only each key: exit 0 (.rel/build-0325.log; build.py takes one --only per run, so it ran once per key). Fresh reviewer: Factory/Reviews/reflow-async-names-05-07-reading-back-what-clients-left.md, verdict accept, no fixes. The mcp.json files show LF-to-CRLF churn from verify only; leave them out of the commit. No default taken. Nothing staged or committed.
- 2026-12-08 00:02 lane-1: verify 7 recipes: 7 verified
- 2026-12-08 00:02 lane-1: reflow review of 7 recipes: a separate reviewer run started
- 2026-12-08 00:03 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 00:03 lane-1: gates passed; done
