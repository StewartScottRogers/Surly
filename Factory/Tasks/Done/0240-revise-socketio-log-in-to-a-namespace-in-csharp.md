# Revise socketio-log-in-to-a-namespace-in-csharp as its review asks
key: revise-socketio-log-in-to-a-namespace-in-csharp-2026-12-05
kind: revision
recipe: socketio-log-in-to-a-namespace-in-csharp
depends: []
status: done
## Why
The review in 0139-review-socketio-log-in-to-a-namespace-in-csharp.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/05-new-protocols/chapters/06-securing-the-new-protocols/recipes/socketio-log-in-to-a-namespace-in-csharp/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 runner: written from 0139-review-socketio-log-in-to-a-namespace-in-csharp.md's send-back.
- 2026-12-06 01:33 lane-1: started as author
- 2026-12-06 lane-1 author: finding 1 fixed: `program.cs` takes a `bearer` word (sets `XOAuth2Bearer` from the password argument); cases `token-as-bearer-joins`, `wrong-bearer-refused`, `bearer-over-plain-refused` added; "so no CurlAuthenticationOptions logs in..." cut from `token-as-password-refused`; last Discussion paragraph rewritten. Finding 2 not changed: the review calls it non-blocking, and the claim rests on rfc8446 (no server-side check exists to assert it). lint clean; verify.py: verified (12 cases); build --only clean. No defaults taken. Fresh review is the runner's lane. Note: the console recipe socketio-log-in-to-a-namespace may need the same --oauth2-bearer case (reviewer's note); not touched, out of lane.
- 2026-12-06 01:36 lane-1: verify socketio-log-in-to-a-namespace-in-csharp: exit 0: socketio-log-in-to-a-namespace-in-csharp: verified
- 2026-12-06 01:36 lane-1: review of socketio-log-in-to-a-namespace-in-csharp: a separate reviewer run started
- 2026-12-06 01:39 lane-1: review of socketio-log-in-to-a-namespace-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-06 01:39 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 01:39 lane-1: verify socketio-log-in-to-a-namespace-in-csharp: exit 0: socketio-log-in-to-a-namespace-in-csharp: verified
- 2026-12-06 01:39 lane-1: gates passed; done
