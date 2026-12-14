# Write the recipe https-tell-certificate-failures-apart
key: write-https-tell-certificate-failures-apart
kind: recipe
recipe: https-tell-certificate-failures-apart
depends: []
status: done
## Why
The book shows the untrusted case many times, but the planner found no recipe that shows an expired certificate or a wrong host name on a fetch, or that compares the three.

Title: Telling Certificate Failures Apart
Place: `Book/parts/06-scenarios/chapters/14-working-against-real-servers/recipes/https-tell-certificate-failures-apart/` (a new chapter, "Working Against Real Servers": what changes when the other end is a server you do not run)
Task, from the reader's side: A secure fetch fails on the certificate. You want to know whether it has expired, names another host, or comes from an authority you do not trust, because each has a different fix and none of them is -k.

Cases to aim for; each is claimed only if a case proves it:
- an expired certificate
- a certificate for another host name
- a certificate from an authority the client does not trust
- the same request succeeding once the cause is fixed
- an http-level error over a good certificate is not a certificate failure

Every case stays on loopback: CI must not depend on a public host. The Discussion says what differs against a real one. The exit code can differ by platform. On Windows (Schannel), the pinned curl gave exit 35, not 60, for an expired certificate on a public test host on 2026-12-13. If the cases confirm it, claim it per platform (`platforms`) and say so in the Discussion. If upstream curl differs on the same platform, it is a Curl fault: write it in the inbox. Where surl cannot play the server, use a small stand-in the recipe makes in front of the reader, as `resumable-upload-resume-a-broken-upload` does, say so, and add a row to the newest `Documentation/Bug-Reports/*-Surl-bug-report.md` unless it is there. If nothing honest is possible, park it with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold https-tell-certificate-failures-apart` made the folder; the recipe is written as `Book/AI.md` and the writer guide say
- [x] The chapter has a `chapter.adoc` with its introduction written (the first recipe of the chapter writes it)
- [x] Every claim is a case; `verify.py https-tell-certificate-failures-apart` was run against the pinned programs and its result is recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py https-tell-certificate-failures-apart` and `build.py --only https-tell-certificate-failures-apart` are clean; the plan row is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 15:48 lane-1: started as author
- 2026-12-13 lane-1 (author): recipe written with 16 cases; `lint.py` 0 findings; `verify.py` verified 16 of 16 on Windows against `.rel/p36` (Surl v0.1.18, Curl v0.4.0-preview.22), Linux and macOS not run; `build.py --only` clean; plan row `drafted` (set by the scaffold). `run.sh` and `run.ps1` were also run by hand and printed the expired certificate's fields. `chapter.adoc` already existed, introduction written by 0544; not changed.
- Found: with `--cacert`, expired, wrong-name and unknown-authority certificates all give exit 60 on Windows, and the pinned curl matched upstream curl 8.22.0 (Schannel) in exit code and message. The planner's exit 35 reproduces only against a public host checked by the system store (expired.badssl.com, both curls, checked by hand, not a case), so it is not claimed per platform and is not a Curl fault. Also on Windows, a private authority's good certificate is refused (60, revocation status unknown) without `--ssl-no-revoke`; claimed for windows.
- default taken: a claim with no source is not written (the exit 35). decision-pending, in the inbox. No stand-in and no Surl request row: surl serves all four certificates. The review lane writes `review.md`.
- 2026-12-13 15:54 lane-1: verify https-tell-certificate-failures-apart: exit 0: https-tell-certificate-failures-apart: verified
- 2026-12-13 15:54 lane-1: review of https-tell-certificate-failures-apart: a separate reviewer run started
- 2026-12-13 16:00 lane-1: review of https-tell-certificate-failures-apart: the reviewer run ended after 7 min, exit 0
- 2026-12-13 16:00 lane-1: the reviewer changed .generated/claims.adoc, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-13 16:01 lane-1: verify https-tell-certificate-failures-apart: exit 0: https-tell-certificate-failures-apart: verified
- 2026-12-13 16:01 lane-1: gates passed; done
