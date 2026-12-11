<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: har-record-transfers-to-a-har-file

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14) and Book/AI.md, with recipe.yml, recipe.adoc and verified.yml read, `verify.py har-record-transfers-to-a-har-file` re-run on Windows with the pins in `.rel/p33` (verified, 17 of 17 cases pass), and `lint.py` run after the fixes (no errors; only the warnings for links to recipes not written yet). This is a fresh review of the revision that answered the earlier send-back. No case was changed or added.

## Fixed by the reviewer

1. Item 4, truth. "A large `connect` points at the network instead, and a large `receive` at a large body or a slow link" had no case: only `wait` is ever made large (`wait-shows-the-delay`). Removed; the paragraph now ends at what the slow-server case proves.
2. Item 4, truth. "`--har transfers.har` writes the file once `curl` is done" claimed a timing no case checks (the cases check only that the file exists after the run). Now "writes the file and changes nothing else", which `solution` proves.

## Earlier findings, now met

3. Item 7: the 401 to the anonymous `POST` is explained (login judged before method) and points at <<http-see-both-sides-of-a-request>>, which proves the order and names `--allow-uploads` and an account as what gets a write accepted. A pointer, not a prerequisite, so item 8 holds.
4. Items 4 and 12: `entries-in-order` and `post-data` now match `&` alone, so the escape the prose names is pinned.
5. Item 4: the claim about readers of HAR files is cut to "browsers and HAR viewers open one", cited to <<har-spec>>.
6. Item 6: `--directory site` is now explained in the closing paragraph on the options, with `-s` and `-o`.

## Passed

7. Items 1 to 3: the Solution is one `curl --har` against a plain `surl`; nothing in it exists only to make the test pass. The `https`, `--fault`, `-d`, `-H` and `-f` pieces each back a Discussion claim.
8. Items 5, 6 and 9: every option used (`--har`, `-H`, `-d`, `-o`, `-s`, `-f`, `--cacert`, `--extended-help`; `--directory`, `--cert`, `--key`, `--fault`) is said in the Discussion with what it does here. HTTP, HAR, JSON, URL and TLS are spelled out on first use.
9. Items 10, 11 and 14: the voice is plain and dry, with no exclamation marks, "simply" or "just". The one-sentence Problem names HAR, the browser network panel and the contrast with `-v`. Every Discussion paragraph is one idea and at most 56 words.
10. Item 12: case ids and claims name the fields, the `-1` rule, the exit codes 0, 7 and 22, replace-not-append, and the `&` escape, enough to port from.
11. Item 13: when not to use it is named: `surl --trace-ascii` for the server's side, record-replay to replay a run, OpenTelemetry to send timings to a tracing system. Those two links and the two See Also siblings point at backlog recipes; lint warns and the site shows them as to come.
