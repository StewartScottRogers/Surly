<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-receive-spans-from-a-client-in-csharp

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 5 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. Each test has its own server, so order does not matter.
2. The background exporter is an `HttpClient` that posts after half a second; the wait has a 30 second limit and no lower bound is claimed.
