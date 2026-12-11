<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: har-record-transfers-to-a-har-file-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `Book/AI.md`, `recipe.yml` (4 cases), `record-har.cs`, `mcp.json` and `verified.yml` (all 4 cases pass on Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, 2026-12-11). verify.py was not re-run: the fixes below touch prose only. No cases were changed or added.

1. Item 9, fixed. The Problem used "HAR" before it was spelled out; the Discussion spelled it out later. The Problem now says "a Hypertext Transfer Protocol (HTTP) Archive (HAR) viewer", and the Discussion paragraph begins "A HAR file is JavaScript Object Notation (JSON)…" so nothing is spelled out twice.
2. Item 14, fixed. Three Discussion paragraphs ran over 60 words (66, 71, 70). Split: the HAR paragraph before the `-s`/`-o` sentence, the `timings` paragraph before "A time that does not apply", and the refused paragraph before "The file is still written." The longest paragraph is now 57 words.
3. Item 5, fixed. "The `curl` tool refuses any file outside `CURL_MCP_ROOT`" claimed more than the cases prove: only a `--har` path is tested (`outside-the-root`). Now "refuses a `--har` path outside `CURL_MCP_ROOT`, as the last case below shows."
4. Item 7, not fixed. The `PathRefused` refusal is explained (both hosts are confined to `CURL_MCP_ROOT`), but the Discussion does not say the loosening: name a wider folder in `CURL_MCP_ROOT`. Left out because no case shows it; a case that sets the root to the parent folder and writes `../transfers.har` would let the author add one sentence.
5. Item 4, noted. "`curl` replaces the file on each run" has no case here; it points at `replaces-the-file` in `har-record-transfers-to-a-har-file`, which proves it on the console. Acceptable as a pointer, since the agent's `curl` tool runs the same `curl`.
6. Item 8, noted. `<<har-record-transfers-to-a-har-file-in-csharp>>` in See Also points at a recipe not written yet (lint reports it; it is in `editorial/plan.yml`). The site shows it as to come; nothing to fix here.

Items 1 to 3, 6, 10 to 13 hold: the Solution does what the Problem asks and no more; every option (`--har`, `-s`, `-o`, surl's `--fault`, `listen_urls`, `files`, `arguments`) is said with what it does here; the voice is dry with no banned words; the claims are specific enough to port; and the last paragraph names `surl-mcp`'s own record and the slow-path recipe for readers with the nearby problem.
