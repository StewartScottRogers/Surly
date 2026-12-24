<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: client-hints-ask-a-client-for-hints

Verdict: ready for an independent review

Checked by the writer, not an independent reviewer, against `Book/REVIEW.md`, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS have not run.

1. All 11 cases pass twice in a row; lint is clean.
2. curl does not act on `Accept-CH` or `Critical-CH`, over http or https. The recipe says so and sends the hint with `-H`.
3. What a browser does is cited (RFC 8942, Client Hints Infrastructure), not tested.
4. The path is `/menu.html` because surl answers `/` with 404 when no rule matches: it has no index file here.
