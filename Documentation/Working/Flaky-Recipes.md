<!-- Copyright (c) 2026 Stewart Rogers. -->
# Flaky recipes

A full CI run makes about 3,500 recipe runs, and one of them often needs a retry, a different one each time. The website then says one fewer than all (ADR-0030). Fix a flake when the log shows its cause; do not spend a CI run chasing one.

| Recipe | Platform | What happened | State |
|---|---|---|---|
| `http-find-the-client-that-misbehaved-in-csharp` | Linux | port clash | fixed in `verify.py` (ports below 32768) |
| `cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` | Windows | whole-second Last-Modified | fixed in the recipe |
| `segments-download-a-file-in-parallel-ranges-in-csharp` | macOS, 3 runs | hangs 300 seconds; not reproduced in 3,636 runs on CI Macs | open: `verify.py` prints what a stuck program awaits, so read that in the log next time |
| `ratelimit-pace-wait-for-a-rate-limit-to-reset` | Windows, run 49233140511 | case `parallel-at-once`: the third request landed in the next window | open |
| `surl-recover-a-pipeline-from-a-midway-fault` | Linux, runs 51148671864 and 51423600570 | case `three-cuts`: 2 log lines, not 3: a restart killed surl before it logged the cut | fixed in the recipe: it waits before each restart |
