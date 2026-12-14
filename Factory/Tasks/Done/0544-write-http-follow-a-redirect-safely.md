# Write the recipe http-follow-a-redirect-safely
key: write-http-follow-a-redirect-safely
kind: recipe
recipe: http-follow-a-redirect-safely
depends: []
status: done
## Why
No recipe teaches `-L`: in the published index it appears only as an example command in the code-generation recipes. Real servers redirect http to https, and a bare `curl` then exits 0 with an empty or useless body, which an agent takes for success.

Title: Following a Redirect Safely
Place: `Book/parts/06-scenarios/chapters/14-working-against-real-servers/recipes/http-follow-a-redirect-safely/` (a new chapter, "Working Against Real Servers": what changes when the other end is a server you do not run)
Task, from the reader's side: You fetch an address that answers with a redirect. You want curl to follow it to the file, stop at a loop, and never hand your login to another host.

Cases to aim for; each is claimed only if a case proves it:
- without `-L`: the 3xx status, the exit code, and `%{redirect_url}`
- `-L` reaches the file, with `%{num_redirects}` and `%{url_effective}`
- `--max-redirs` stops a loop, with its exit code
- a login given with `-u` is not sent to a second host or port, and what `--location-trusted` changes
- `--proto-redir` refuses a redirect to a scheme the reader did not allow
- what a 302 and a 307 each do to a POST

Every case stays on loopback: CI must not depend on a public host. The Discussion says what differs against a real one. A surl `--fault error` reply takes a status and a body, not a `Location` header, as far as the planner found. Where surl cannot play the server, use a small stand-in the recipe makes in front of the reader, as `resumable-upload-resume-a-broken-upload` does, say so, and add a row to the newest `Documentation/Bug-Reports/*-Surl-bug-report.md` unless it is there. If nothing honest is possible, park it with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold http-follow-a-redirect-safely` made the folder; the recipe is written as `Book/AI.md` and the writer guide say
- [x] The chapter has a `chapter.adoc` with its introduction written (the first recipe of the chapter writes it)
- [x] Every claim is a case; `verify.py http-follow-a-redirect-safely` was run against the pinned programs and its result is recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py http-follow-a-redirect-safely` and `build.py --only http-follow-a-redirect-safely` are clean; the plan row is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 15:32 lane-1: started as author
- 2026-12-13 lane-1 (author): wrote the recipe and the chapter 14 introduction. `verify.py http-follow-a-redirect-safely` against `.rel/p36` (surl 0.1.18, Curl v0.4.0-preview.22), Windows only: **verified**, all cases pass. `lint.py` 0 findings, `build.py --only` clean, plan row `drafted`. Found: surl 0.1.18 cannot send a redirect (`--fault error` refuses `reply=302 Found`, exit 2; a case records it), so `redirect-server.py`, a standard-library stand-in, issues them and surl is the destination (http, ftp, and a login-protected listener). Added row 26 to `Documentation/Bug-Reports/2026-12-11T1520-Surl-bug-report.md`. Every case the task aimed for is proved, plus -f, -H Authorization, --post302, -X POST and dict refused. `--post301`/`--post303` are not claimed (no case). The Solution starts two servers; the private surl is started only for the cases. Default taken: tier scenarios, chapter and title as planned. No bibliography change. No `editorial/log.md` line (outside what an author lane may change; the inbox line carries the proposal). `review.md` left to the review lane. Status proposed, decision-pending.
- 2026-12-13 15:36 lane-1: verify http-follow-a-redirect-safely: exit 0: http-follow-a-redirect-safely: verified
- 2026-12-13 15:36 lane-1: review of http-follow-a-redirect-safely: a separate reviewer run started
- 2026-12-13 15:39 lane-1: review of http-follow-a-redirect-safely: the reviewer run ended after 3 min, exit 0
- 2026-12-13 15:39 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-13 15:39 lane-1: verify http-follow-a-redirect-safely: exit 0: http-follow-a-redirect-safely: verified
- 2026-12-13 15:39 lane-1: gates passed; done
