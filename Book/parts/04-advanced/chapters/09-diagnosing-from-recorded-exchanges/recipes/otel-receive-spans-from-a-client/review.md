<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-receive-spans-from-a-client

Verdict: accept. This is an independent review, by a reviewer who did not write the recipe.

Checked against Surl v0.4.0-preview.32 and Curl v0.4.0-preview.31 on Windows only: all 15 cases pass; `lint.py` is clean. Linux and macOS have not run.

1. Fixed: a read answers at most 100 spans, which the recipe did not say, so a busy test could miss some unnoticed. The Discussion now explains `limit`, `after` and `has_more`; new case `one-page-at-a-time`.
2. Fixed: the advice to choose the trace held only for a client that follows a `traceparent`. It now says that `curl` does, and what to ask by when a client does not.
3. Fixed: that the store is in memory cited Surl's README, which does not mention the receiver. It now names `surl --aihelp http`, which does.
4. Minor, left: the Solution shows three fixtures that only later cases use.
