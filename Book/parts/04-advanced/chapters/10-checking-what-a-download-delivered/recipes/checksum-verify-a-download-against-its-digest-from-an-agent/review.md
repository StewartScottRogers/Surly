<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: checksum-verify-a-download-against-its-digest-from-an-agent

Verdict: accept, with findings the reviewer fixed

Reviewed on 2027-01-01 by a reviewer who did not write this recipe, against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, with surl 1.0.0 and curl from the current pins on Windows. After the fixes `lint.py` is clean and `verify.py --no-write` reports the recipe verified on Windows. Linux and macOS were not run in this review; `verified.yml` was not written.

1. Fixed: "Every file `-o` writes must lie inside `CURL_MCP_ROOT`" had no case. Removed.
2. Fixed: The claim and prose said the refusal is a tool error, but the program never printed it. The program now prints `tool error`, and the three refusal cases expect it.
