<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-refuse-to-reset-a-real-directory

Verdict: accept with fixes

Checked against `Book/REVIEW.md`; `recipe.yml`, `recipe.adoc`, `reset-guard.cs` and `verified.yml`; the Surl source at d865bc0e1 (release v0.1.16: `SurlServer.cs`, `ComposedStores.cs`, `ContentStore.Control.cs`); and a run on 2026-12-03 on Windows with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8: `verify.py` passes all 4 cases (3 before the added one), `lint.py` reports 0 findings, `build.py` succeeds.

## Findings

1. Fixed, case added: the Problem asks that no file in the folder is touched, but the cases showed only that both names remained and answered `200`; a truncated or rewritten file would have passed. Added `contents-untouched`, which runs the same program and checks the contents of `data/report.txt` and `data/draft.txt` after the refusal. The Discussion now says "their contents as they were". The three earlier cases are unchanged.
2. Fixed: the Discussion said `surl` warns about anonymous access at start, and no case showed it. The source writes the warning to the server's log, but this program never reads the log. The clause is removed.
3. Fixed: `ListenUrls` with port `0` and `BoundUrl` were used and not explained (rubric item 6). Added one sentence.
4. Fixed: the exit codes were not explained. Added that the program exits `1` on a caught refusal and `0` when the reset succeeds, and that the codes are the program's own.
5. No change needed: the two refusal messages match the cases and the source, where a store on disk refuses reset, snapshot and restore. The Discussion names no option that loosens the refusal, and I saw none in the source read; serving from memory, shown by `in-memory`, is the alternative it gives.
