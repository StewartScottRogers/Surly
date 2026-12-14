# Write the recipe http-wait-as-long-as-retry-after-says
key: write-http-wait-as-long-as-retry-after-says
kind: recipe
recipe: http-wait-as-long-as-retry-after-says
depends: []
status: done
## Why
The retry recipes (`http-retry-a-flaky-endpoint`, `http-retry-through-a-busy-server`, `http-give-up-within-a-time-budget`) set the delay themselves. No case sends a `Retry-After` header; `ratelimit-pace-wait-for-a-rate-limit-to-reset` covers the RateLimit fields, and its prose only mentions this one.

Title: Waiting as Long as Retry-After Says
Place: `Book/parts/06-scenarios/chapters/14-working-against-real-servers/recipes/http-wait-as-long-as-retry-after-says/` (a new chapter, "Working Against Real Servers": what changes when the other end is a server you do not run)
Task, from the reader's side: A server answers 429 or 503 with a Retry-After header. You want curl to wait that long and try again, but never longer than you can afford.

Cases to aim for; each is claimed only if a case proves it:
- `--retry` waits as long as a `Retry-After` in seconds says, judged by a lower bound on the elapsed time
- the same for the HTTP-date form
- `--retry-max-time` gives up when the wait is too long, with its exit code
- a status curl does not retry is tried once, and the server counts the requests

Every case stays on loopback: CI must not depend on a public host. The Discussion says what differs against a real one. Keep the waits to one or two seconds, and claim bounds, never exact times. Where surl cannot play the server, use a small stand-in the recipe makes in front of the reader, as `resumable-upload-resume-a-broken-upload` does, say so, and add a row to the newest `Documentation/Bug-Reports/*-Surl-bug-report.md` unless it is there. If nothing honest is possible, park it with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold http-wait-as-long-as-retry-after-says` made the folder; the recipe is written as `Book/AI.md` and the writer guide say
- [x] The chapter has a `chapter.adoc` with its introduction written (the first recipe of the chapter writes it)
- [x] Every claim is a case; `verify.py http-wait-as-long-as-retry-after-says` was run against the pinned programs and its result is recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py http-wait-as-long-as-retry-after-says` and `build.py --only http-wait-as-long-as-retry-after-says` are clean; the plan row is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 15:39 lane-2: started as author
- 2026-12-13 lane-2 (author): recipe written, 13 cases. `verify.py http-wait-as-long-as-retry-after-says` with `.rel/p36` (Surl 0.1.18, Curl 0.4.0-preview.22, reporting 8.23.0) on Windows: `verified`, 13/13; Linux and macOS not run. `lint.py` 0 findings (first run: `-S` unexplained, fixed), `build.py --only` clean, plan row `drafted`. Chapter and its `chapter.adoc` already existed (task 0544); introduction left as it was. Found: `surl --fault error` sets status and body, no header, so `busy-server.py` stands in and times the gap itself; request row 27 added. `Retry-After` replaces `--retry-delay` both ways; `-m` does not cap the wait. Difference from upstream curl 8.22.0: with `-f` and a `Retry-After` past `--retry-max-time`, Curl exits 22, upstream exits 0. Default taken: "A failing case: program or book" (curl's documentation of `-f` agrees with 22, so the claim stands; not filed; question in the inbox). Default taken: tier, chapter and title as planned. Bibliography gained `curl-adr-0094`. Output is `decision-pending` for the author's accept; not committed.
- 2026-12-13 15:44 lane-2: verify http-wait-as-long-as-retry-after-says: exit 0: http-wait-as-long-as-retry-after-says: verified
- 2026-12-13 15:44 lane-2: review of http-wait-as-long-as-retry-after-says: a separate reviewer run started
- 2026-12-13 15:48 lane-2: review of http-wait-as-long-as-retry-after-says: the reviewer run ended after 3 min, exit 0
- 2026-12-13 15:48 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-13 15:48 lane-2: verify http-wait-as-long-as-retry-after-says: exit 0: http-wait-as-long-as-retry-after-says: verified
- 2026-12-13 15:48 lane-2: gates passed; done
