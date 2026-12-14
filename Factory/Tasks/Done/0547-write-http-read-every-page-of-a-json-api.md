# Write the recipe http-read-every-page-of-a-json-api
key: write-http-read-every-page-of-a-json-api
kind: recipe
recipe: http-read-every-page-of-a-json-api
depends: []
status: done
## Why
Paging is covered only for a container registry (`oci-list-tags-with-a-registry-token` and its twins). An ordinary JSON API is what an agent meets most.

Title: Reading Every Page of a JSON API
Place: `Book/parts/06-scenarios/chapters/14-working-against-real-servers/recipes/http-read-every-page-of-a-json-api/` (a new chapter, "Working Against Real Servers": what changes when the other end is a server you do not run)
Task, from the reader's side: An API returns its list a page at a time and names the next page in a Link header. You want every page, in order, and to stop at the end.

Cases to aim for; each is claimed only if a case proves it:
- the first page, with its `Link` header read by `%header{link}`
- following `rel="next"` to the last page collects every item once
- a page that fails part-way stops the walk with a nonzero exit, so a partial list is never taken for the whole
- a next link to another host is not followed with the login

Every case stays on loopback: CI must not depend on a public host. The Discussion says what differs against a real one. The loop must run on all three platforms as verify runs it. If no console form does, use a fixture script and say so. Where surl cannot play the server, use a small stand-in the recipe makes in front of the reader, as `resumable-upload-resume-a-broken-upload` does, say so, and add a row to the newest `Documentation/Bug-Reports/*-Surl-bug-report.md` unless it is there. If nothing honest is possible, park it with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold http-read-every-page-of-a-json-api` made the folder; the recipe is written as `Book/AI.md` and the writer guide say
- [x] The chapter has a `chapter.adoc` with its introduction written (the first recipe of the chapter writes it)
- [x] Every claim is a case; `verify.py http-read-every-page-of-a-json-api` was run against the pinned programs and its result is recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py http-read-every-page-of-a-json-api` and `build.py --only http-read-every-page-of-a-json-api` are clean; the plan row is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 16:01 lane-2: started as author
- 2026-12-13 lane-2 (author): recipe written and `drafted`. `verify.py http-read-every-page-of-a-json-api` against `.rel/p36` (Surl 0.1.18, Curl 0.4.0-preview.22) on Windows: **verified**, 19 of 19 cases; Linux and macOS not run. `lint.py` 0 findings, `build.py --only` clean. The chapter and its introduction already existed (0544), so `chapter.adoc` is unchanged. surl 0.1.18 has no `--add-header` (exit 2) and sends no `Link`, so the API is a Python stand-in, `api-server.py`; surl is the other host a next link leads to. No Surl request row added: row 3 (extra response header fields per path, BL-2899) of `2026-12-11T1520-Surl-bug-report.md` already asks for it. The loop is `walk.sh`, run with `sh` as verify runs it. Added bibliography key `rfc8288`. No Curl or Surl fault found. Defaults taken: the Solution starts only the stand-in (as `http-follow-a-redirect-safely` leaves out its third server), and the Discussion gives the `surl` command.
- 2026-12-13 16:05 lane-2: verify http-read-every-page-of-a-json-api: exit 0: http-read-every-page-of-a-json-api: verified
- 2026-12-13 16:05 lane-2: review of http-read-every-page-of-a-json-api: a separate reviewer run started
- 2026-12-13 16:13 lane-2: review of http-read-every-page-of-a-json-api: the reviewer run ended after 8 min, exit 0
- 2026-12-13 16:13 lane-2: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, api-server.py, recipe.adoc, recipe.yml, run.ps1, run.sh, walk.sh; lint, verify and build again
- 2026-12-13 16:14 lane-2: verify http-read-every-page-of-a-json-api: exit 0: http-read-every-page-of-a-json-api: verified
- 2026-12-13 16:14 lane-2: gates passed; done
