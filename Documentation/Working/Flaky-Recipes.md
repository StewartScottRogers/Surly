<!-- Copyright (c) 2026 Stewart Rogers. -->
# Flaky recipes

A full CI run makes about 3,500 recipe runs, and one of them often needs a retry, a different one each time. The website then says one fewer than all (ADR-0030). Fix a flake when the log shows its cause; do not spend a CI run chasing one.

| Recipe | Platform | What happened | State |
|---|---|---|---|
| `http-find-the-client-that-misbehaved-in-csharp` | Linux | port clash | fixed in `verify.py` (ports below 32768) |
| `cache-dir-reuse-downloads-from-a-disk-cache-from-an-agent` | Windows | whole-second Last-Modified | fixed in the recipe |
| `segments-download-a-file-in-parallel-ranges-in-csharp` | macOS, 4 runs, the last 52204266596 | hangs 300 seconds and prints nothing; not reproduced in 3,636 runs on CI Macs | open: in the last run `dotnet-dump` got no answer from either process in 60 seconds, so the .NET runtime itself was stuck, not only the recipe's code. `verify.py` now also takes the native stacks with `sample`: read them in the log next time |
| `http-cancel-a-download-midway` | macOS, run 52204266596 | case `client-goes-on`: after the cancelled download the next request reported no new connection | open: seen once |
| `http-cancel-a-stuck-transfer` | Windows, run 52637525554 | case `solution`: `given up after: 1.0 s`; the program's clock started after the countdown, so it could read just under a second | fixed in the recipe: the clock starts first |
| `ratelimit-pace-wait-for-a-rate-limit-to-reset` | Windows, runs 49233140511 and 52519456841 | case `parallel-at-once`: an answer came before the third request was sent, so curl held it to the next window | fixed in the recipe: the server keeps those answers back for a second |
| `http-post-a-form-with-curl-mime` | macOS, run 52519456841 | `0 bytes sent`, not 325: Curl sends the head and a small form apart, and surl's 405 came between | fixed in Curl v1.0.0; first try on all three platforms, run 52637525554 |
| `surl-recover-a-pipeline-from-a-midway-fault` | Linux, runs 51148671864 and 51423600570 | case `three-cuts`: 2 log lines, not 3: a restart killed surl before it logged the cut | fixed in the recipe: it waits before each restart |
| `masque-run-http3-through-a-masque-proxy-from-an-agent` | Windows, run 52961194650 | case `connect-ip`: curl exit 56, `QUIC: the datagram channel failed` | open: seen once, told to Curl |
| `content-digest-check-a-body-with-digest-fields` | Windows, run 52961194650 | cases `request-fields` and the like: the right header lines, each followed by a blank line | fixed in the recipe: carriage returns are stripped before comparing |
| `http-listen-on-a-unix-socket` | Linux, run 53275335121 | case `host-is-only-a-name`: exit 7; the wait loop read the `Listening on` line the case before had left, so curl ran before the socket existed | fixed in the recipe, and in four others with the same helper: the file is emptied before the program starts |
