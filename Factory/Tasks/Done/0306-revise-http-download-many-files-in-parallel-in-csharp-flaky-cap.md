# Make the equal-cap case of http-download-many-files-in-parallel-in-csharp robust to timing
key: revise-http-download-many-files-in-parallel-in-csharp-flaky-cap
kind: revision
recipe: http-download-many-files-in-parallel-in-csharp
depends: []
status: done
## Why
CI run 47782357885 (2026-12-07, Surl v0.1.17, Curl preview.13) failed case `equal-cap-opens-more` once on Linux: the server served 6 connections where the case expects 9 or more; the re-run of the same job passed. The count depends on how fast the 50 requests complete, so the claim is about timing, not behaviour. See also Decisions-Inbox 0011 (MaxConnectionsPerHost).
## Acceptance
- [x] The case claims only what holds on every run on every platform (for example, the client never exceeds its cap, or more than one connection is used), or the program makes the requests overlap deterministically (each response held until the cap is reached)
- [x] `verify.py http-download-many-files-in-parallel-in-csharp` passes ten times in a row locally
- [x] C# changes follow the human-readable-csharp skill
- [ ] lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-07 operator: filed from CI run 47782357885 (flaky on ubuntu shard 4, passed on re-run).
- 2026-12-07 09:59 lane-1: started as author
- 2026-12-07 10:55 lane-1 (author): measured first: locally (Windows, p29 pins) the old `equal` run served 23 connections on 10 of 10 runs, with at most 7 open at once by the server's records; CI once got 6. Fix: in the `equal` run only, the server holds each response 250 ms (`SurlFault.Delay` at `FaultStage.Command`), so the fifty requests overlap however fast the machine is, and the program prints `most connections open at once`, counted from `SurlServer.Exchanges` (each connection open from its first recorded byte to its last; a close is counted before an open at a tie, since the client opens a new connection only after reading the old one's last byte). Case `equal-cap-opens-more` renamed `equal-cap-fills-the-limit`: claims exactly 8 at once and at least 8 served; the churn (more than eight served) is no longer claimed, and the Discussion paragraph for a cap of 8 is rewritten to match. Other cases unchanged. Default taken: "A claim with no source" (the timing-bound churn claim dropped; decision-pending, inbox entry 0306 beside 0011). Gates: `lint.py <key>` 0 findings; `verify.py <key>` verified 10 of 10 runs in a row (env p29, `UseAppHost=false` as in inbox 0265); `build.py --only <key>` clean. C# written to the human-readable-csharp skill (named local function `MostOpenAtOnce`, explicit types, one LINQ step per line). Last Acceptance box left for the review lane.
- 2026-12-07 10:06 lane-1: verify http-download-many-files-in-parallel-in-csharp: exit 0: http-download-many-files-in-parallel-in-csharp: verified
- 2026-12-07 10:06 lane-1: review of http-download-many-files-in-parallel-in-csharp: a separate reviewer run started
- 2026-12-07 10:08 lane-1: review of http-download-many-files-in-parallel-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-07 10:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-07 10:08 lane-1: verify http-download-many-files-in-parallel-in-csharp: exit 0: http-download-many-files-in-parallel-in-csharp: verified
- 2026-12-07 10:08 lane-1: gates passed; done
