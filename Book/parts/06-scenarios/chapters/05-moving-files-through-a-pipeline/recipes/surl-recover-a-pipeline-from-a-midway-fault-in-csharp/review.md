<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-a-pipeline-from-a-midway-fault-in-csharp
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, program.cs, verified.yml, Surl.Api 0.1.16's documentation and Surl ADR-0188; `verify.py` run on windows on 2026-12-05 with the .rel/p23 pins (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8): verified, 3 of 3 cases pass; `lint.py`: 0 findings.

## Findings
1. Fixed: `HTTPS`, `URL` and `ID` were not spelled out, and `FTPS` was not tied to its expansion.
2. Fixed: "the password never crosses in the clear (<<rfc4217>>)" said "never" with no case, and cited a request for comments for the from-the-first-byte form of `ftps://`. It now says the password is sent encrypted, cites the Surl README for that form, and cites RFC 4217 for FTP over TLS.
3. Fixed: the Discussion did not say how far the retry goes. It now says, from `program.cs`, that a `CurlException` from a step gets that step one more run and a second failure is not caught. No case covers a second failure.
4. No change needed: the three cases carry the claims about the cut, the retry, the exchange counts, the stored object and the `FaultApplied` event. `FaultClose.Graceful` sending `close_notify` and `Reset` being the default agree with ADR-0188 and the Surl.Api documentation.
5. No case added or changed. `build.py` was not run in this review.
