# Make the equal-cap case of http-download-many-files-in-parallel-in-csharp robust to timing
key: revise-http-download-many-files-in-parallel-in-csharp-flaky-cap
kind: revision
recipe: http-download-many-files-in-parallel-in-csharp
depends: []
status: ready
## Why
CI run 47782357885 (2026-12-07, Surl v0.1.17, Curl preview.13) failed case `equal-cap-opens-more` once on Linux: the server served 6 connections where the case expects 9 or more; the re-run of the same job passed. The count depends on how fast the 50 requests complete, so the claim is about timing, not behaviour. See also Decisions-Inbox 0011 (MaxConnectionsPerHost).
## Acceptance
- [ ] The case claims only what holds on every run on every platform (for example, the client never exceeds its cap, or more than one connection is used), or the program makes the requests overlap deterministically (each response held until the cap is reached)
- [ ] `verify.py http-download-many-files-in-parallel-in-csharp` passes ten times in a row locally
- [ ] C# changes follow the human-readable-csharp skill
- [ ] lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-07 operator: filed from CI run 47782357885 (flaky on ubuntu shard 4, passed on re-run).
