# Revise http-refuse-an-oversized-request-head-in-csharp as its review asks
key: revise-http-refuse-an-oversized-request-head-in-csharp-2026-12-04
kind: revision
recipe: http-refuse-an-oversized-request-head-in-csharp
depends: []
status: done
## Why
The review in 0082-review-http-refuse-an-oversized-request-head-in-csharp.md gave `Verdict: send back`. Its numbered findings, and what would satisfy each, are in `Book/parts/04-advanced/chapters/02-limits-and-faults/recipes/http-refuse-an-oversized-request-head-in-csharp/review.md`.
## Acceptance
- [x] Every finding in review.md marked for the author is satisfied, or the Log says why not
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-04 runner: written from 0082-review-http-refuse-an-oversized-request-head-in-csharp.md's send-back.
- 2026-12-04 16:50 lane-1: started as author
- 2026-12-04 lane-1: revised against the pinned releases in `.rel/p23`, Windows only (Linux and macOS not run). lint 0 findings; verify.py: verified, 5 of 5 cases; build.py --only clean.
  - 1: the program sets `SurlServerOptions.MaxRequestHeadBytes`; its comments, the Solution, the Discussion and the `solution` claim are rewritten; `1k` is gone from the prose. The second argument is now a limit in bytes (default 1024) or `default`.
  - 2: the prose says only that `hello.txt` being in `Files` does not save the request.
  - 3: took the second option: the prose says only that the body is 36 bytes.
  - 4: "in order" removed.
  - 5: the exit 0 comparison is dropped; `-f` cites `curl-manual`, added to `references:`.
  - 6: no change; the two statements stay together.
  - 7: Solution, Discussion, claims and program comments say `session=` followed by that many `x`.
  - 8: the Discussion says how to loosen the limit. Added case `raised-limit` (4096) so the larger-value claim is proved. The 100 KiB figure rests on the property's documentation (`Surl.Api.xml` in 0.1.16), as the finding asks; the cases prove only that the default is between the two lengths tried.
  - 9: `rfc6585` cited and added to `references:`; Request for Comments (RFC) and kibibyte (KiB) spelled out.
  - 10: no change needed; `curl-manual` and `rfc6585` added to See Also.
  - Defaults taken: none from `Policy/Defaults.md`. Nothing added to the Decisions-Inbox. `editorial/log.md` untouched; nothing committed.
- 2026-12-04 16:53 lane-1: verify http-refuse-an-oversized-request-head-in-csharp: exit 0: http-refuse-an-oversized-request-head-in-csharp: verified
- 2026-12-04 16:53 lane-1: review of http-refuse-an-oversized-request-head-in-csharp: a separate reviewer run started
- 2026-12-04 17:04 lane-1: review of http-refuse-an-oversized-request-head-in-csharp: the reviewer run ended after 11 min, exit 0
- 2026-12-04 17:04 lane-1: gates passed; done
