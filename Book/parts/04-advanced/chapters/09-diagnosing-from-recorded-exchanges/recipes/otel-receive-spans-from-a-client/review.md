<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-receive-spans-from-a-client

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 14 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. Every option, refusal and exit code in the Discussion has a case; that the store is in memory rests on `surl`'s README and help.
2. The case `prefix-needs-the-receiver` and the server `prefixed` name a path, `/otel`, that Git Bash rewrites; the Discussion gives `MSYS_NO_PATHCONV=1`.
3. Metrics and protobuf exports are not shown and not claimed.
4. The advice to poll for a client that exports in the background is advice; its case is in the C# twin.
