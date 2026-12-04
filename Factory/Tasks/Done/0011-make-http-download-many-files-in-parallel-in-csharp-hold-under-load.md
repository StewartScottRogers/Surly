# Make http-download-many-files-in-parallel-in-csharp pass under parallel load
key: steady-http-download-many-files-in-parallel-in-csharp
kind: revision
recipe: http-download-many-files-in-parallel-in-csharp
depends: [separate-review-lane]
status: done
## Why
The first unattended shift (0005, verify against p22 on Windows at `-j 8`) found this recipe flaky: case `solution` exited 22 with 47 of 50 downloads, because the per-address limit answered 503 under load. It passed on retry, but CI also runs recipes side by side, and a flaky claim makes every release look broken.
## Acceptance
- [x] The cause is found and fixed in the recipe (a wait on readiness rather than on time, a limit set for the case, or a claim narrowed to what holds), not by lengthening a timeout alone
- [x] `verify.py -j 8 http-download-many-files-in-parallel-in-csharp` passes 10 runs in a row while other recipes run beside it (for example with `--shard` over the rest of its chapter)
- [x] The claim the case proves is unchanged, or the change is in `review.md`
## Log
- 2026-12-02 planner (interactive, at the author's "write them"): written from 0005's Log.
- 2026-12-03 18:32 lane-1: started as author
- 2026-12-03 lane-1 (author): done, on the p23 pins (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8), Windows.
  - Cause: not only load. The old capped case gave 47 of 50 on the first run on an idle machine. At `MaxConnectionsPerHost` 8 the client closes connections and opens replacements; surl can admit a replacement before releasing the closed one, which makes nine against its limit of 8, so 503. A probe against a plain TCP server: caps 1, 4, 5 opened exactly that many connections for 51 requests; caps 6, 7, 8 opened about 12, 18, 21.
  - Fix: the capped case caps at 4 (server limit stays 8) and now also proves "connections the server served: 4". New case `equal-cap-opens-more` (mode `equal`) proves that cap 8 makes the server serve more than eight connections; it exits 0 whatever the statuses, because a refusal depends on timing. Prose, claims and `review.md` updated. No timeout changed.
  - Checks: `lint.py` 0 findings; `verify.py -j 8` on the recipe passed 10 of 10 with `--no-write` while the chapter's other 28 recipes verified beside it in a loop (`-j 6`, `--no-write`; three full passes seen, each 28 of 28); free memory stayed at 80 GB or more. Final `verify.py` with write: verified, 6 cases; `build.py --only` clean.
  - default taken: "A failing case: program or book": book, for this recipe (its claim that an equal cap is enough did not hold). The connection churn looks like a Curl fault ("Which program a fault belongs to": Curl), not confirmed against upstream; decision-pending, inbox entry added, no program task filed.
  - default taken: "A claim with no source": the explanation of the churn is claimed only as far as the new case proves it; the 503 race is the explanation given in the prose.
  - `review.md` still carries the old verdict and findings below my note; the review lane rewrites it. No editorial-log line added (a revision keeps its status).
- 2026-12-03 18:43 lane-1: verify http-download-many-files-in-parallel-in-csharp: exit 0: http-download-many-files-in-parallel-in-csharp: verified
- 2026-12-03 18:43 lane-1: review of http-download-many-files-in-parallel-in-csharp: a separate reviewer run started
- 2026-12-03 18:45 lane-1: review of http-download-many-files-in-parallel-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-03 18:45 lane-1: the reviewer changed .generated/solution.adoc, parallel.cs, recipe.adoc; lint, verify and build again
- 2026-12-03 18:46 lane-1: verify http-download-many-files-in-parallel-in-csharp: exit 0: http-download-many-files-in-parallel-in-csharp: verified
- 2026-12-03 18:46 lane-1: gates passed; done
