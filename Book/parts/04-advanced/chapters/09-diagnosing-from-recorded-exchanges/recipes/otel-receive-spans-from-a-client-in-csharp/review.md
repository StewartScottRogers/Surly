<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-receive-spans-from-a-client-in-csharp

Verdict: accept. This is an independent review, by a reviewer who did not write the recipe.

Checked against Surl v0.4.0-preview.32 and Curl v0.4.0-preview.31 on Windows only: all 5 cases pass; `lint.py` is clean. Linux and macOS have not run.

1. Fixed: "the span the test gets is the one its own request made" held only for a client that follows a `traceparent`; reworded, with the filters to use otherwise.
2. `WaitForEventAsync` returns at once for an event already kept (its API documentation), so the background test cannot miss the export on a slow machine.
