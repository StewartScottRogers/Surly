# Write the recipe har-record-transfers-to-a-har-file
key: write-har-record-transfers-to-a-har-file
kind: recipe
recipe: har-record-transfers-to-a-har-file
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `har` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `har-record-transfers-to-a-har-file`). The surface is the console (surl and curl).

Title: Recording Transfers to a HAR File
Place: `Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/har-record-transfers-to-a-har-file/`
Task, from the reader's side: You want to open curl's requests in a browser's network panel or a HAR viewer, and record them with headers, bodies and timings to a HAR file with --har.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold har-record-transfers-to-a-har-file` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `har` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py har-record-transfers-to-a-har-file` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py har-record-transfers-to-a-har-file` and `build.py --only har-record-transfers-to-a-har-file` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 03:45 lane-1: started as author
- 2026-12-11 04:20 lane-1 (author): scaffolded with plan.py, wrote recipe.yml (17 cases, schema 2) and recipe.adoc. `verify.py har-record-transfers-to-a-har-file` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, all 17 pass (first run broke 2 cases on my regexes: .NET's JSON escapes `&` as `&`; fixed the regexes, not the claims). `lint.py` exit 0 (5 forward references to planned recipes, allowed); `build.py --only` rendered. Plan row status `drafted`. Defaults taken: tier/chapter/title as planned; `protocols: [har]`; schema 2 for an `openssl` setup line (certificate for 127.0.0.1, `--cacert`, not `-k`); the slow server (`--fault delay`) in its own folder since two surl servers cannot share a directory; each case runs one curl and a following case reads the file with `file://` (verify maps only a leading `curl`). Found and inboxed, not claimed: Curl's HAR has empty `statusText` and omits `Host`, `Accept` and `Content-Type` from request headers (Curl fault for the planner); Surl's `--fault ... path=` scope does not fire for HTTP (question for the Surl planner). No Surl server missing, so no row in the Surl request. Proposal line in the inbox; review lane still to run.
- 2026-12-11 03:58 lane-1: verify har-record-transfers-to-a-har-file: exit 0: har-record-transfers-to-a-har-file: verified
- 2026-12-11 03:58 lane-1: review of har-record-transfers-to-a-har-file: a separate reviewer run started
- 2026-12-11 04:00 lane-1: review of har-record-transfers-to-a-har-file: the reviewer run ended after 2 min, exit 0
- 2026-12-11 04:00 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 04:00 lane-1: verify har-record-transfers-to-a-har-file: exit 0: har-record-transfers-to-a-har-file: verified
- 2026-12-11 04:00 lane-1: failed: gate review_accepted: Book/parts/04-advanced/chapters/09-diagnosing-from-recorded-exchanges/recipes/har-record-transfers-to-a-har-file/review.md: verdict is 'send back', not accept. Findings: Checked against Book/REVIEW.md (items 1 to 14) and Book/AI.md, with recipe.yml, recipe.adoc and verified.yml read, `verify.py har-record-transfers-to-a-har-file` re-run on Windows with the pins in `.rel/p33` (Surl 0.1.18, Curl 0.4.0-preview.17: verified, 17 of 17 cases pass), `lint.py` run after the fixes, and two probes against the pinned programs outside the recipe (noted below).  ## Fixed by the reviewer  1. Item 4, truth. The Discussion said "A `&` ... is written as the JSON escape `&`", which says nothing; the character had been lost. A probe with the pinned `curl` (`--har` on `?a=1&b=2` and `-d "x=1&y=2"`) writes `&` in both the URL and `postData.text`. The prose now reads `&`. 2. Item 9, acronyms. HTTP and URL were not spelled out. The first paragraph now opens "A Hypertext Transfer Protocol (HTTP) Archive file, HAR for short", and the entry paragraph spells out Uniform Resource Locator (URL), as the rest of the book does. 3. Item 4, truth. "while `connect` stays small" in the slow-server paragraph had no case (`wait-shows-the-delay` checks `wait` only). Removed. 4. Item 14, length. The `timings` paragraph was 65 words. Split after the list of timings, so "A time that does n
- 2026-12-11 04:00 lane-2: started as author
- 2026-12-11 04:25 lane-2 (author): applied the reviewer's open findings 5 to 8 from review.md. (5) A probe with the pins shows surl's 401 to the anonymous POST carries two Digest `WWW-Authenticate` challenges; `post-data` now pins the Digest challenge, and the prose says surl judges the login before the method, pointing at <<http-see-both-sides-of-a-request>> for the PUT and what makes one accepted (that recipe proves it; no claim here beyond the challenge). (6) Default taken: pin the escape rather than loosen the prose; the probe shows curl writes `&` in both URL and postData, so `entries-in-order` and `post-data` now match `\\u0026` alone and their claims say so. (7) Cut to "Browsers and HAR viewers open one". (8) `--directory site` moved to the closing paragraph with `-s` and `-o`; the 401 paragraph split in two for length. `lint.py` exit 0 (5 forward references, allowed); `verify.py har-record-transfers-to-a-har-file` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 17 of 17; `build.py --only` rendered. The old review.md (send back) stays for the fresh reviewer run to replace.
- 2026-12-11 04:02 lane-2: verify har-record-transfers-to-a-har-file: exit 0: har-record-transfers-to-a-har-file: verified
- 2026-12-11 04:02 lane-2: review of har-record-transfers-to-a-har-file: a separate reviewer run started
- 2026-12-11 04:03 lane-2: review of har-record-transfers-to-a-har-file: the reviewer run ended after 1 min, exit 0
- 2026-12-11 04:03 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 04:03 lane-2: verify har-record-transfers-to-a-har-file: exit 0: har-record-transfers-to-a-har-file: verified
- 2026-12-11 04:03 lane-2: gates passed; done
