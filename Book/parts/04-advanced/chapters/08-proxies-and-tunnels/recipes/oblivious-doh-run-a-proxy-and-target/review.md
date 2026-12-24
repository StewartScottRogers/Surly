<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oblivious-doh-run-a-proxy-and-target

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- The proxy's log is searched for `example`; the sealed bytes are in the log, so the name is absent and not merely unlogged.
- That curl's message gives no reason when the proxy cannot use the target is what the case shows; the reason is in the proxy's `Proxy-Status`.
