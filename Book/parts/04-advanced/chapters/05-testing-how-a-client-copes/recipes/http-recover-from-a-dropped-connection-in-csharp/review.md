<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-recover-from-a-dropped-connection-in-csharp

Verdict: accept with fixes

Checked on 2026-12-04 against `Book/REVIEW.md`, with dotnet 11.0.100, Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (`.rel/p23`) on Windows: after the fixes, verify 4 of 4 cases pass, lint 0 findings, build succeeds. Also read `surl --aihelp testing` for `--fault`. Linux and macOS were not run in this review.

## Findings

1. Fixed, case added: the Discussion says `Path` limits the rule to `/hello.txt`, and no case showed it. Added `other-path`: a request for `/other.txt` gets `200` on the first attempt, the server counts one exchange and no `FaultApplied` event, and `f1` keeps `Remaining` `1`. The three earlier cases are unchanged.
2. Fixed: to support that case, `recover.cs` takes an optional second argument naming the file to fetch (default `hello.txt`) and serves a second file, `other.txt`. Its header comment and server comment say so, and the Discussion has one new sentence.
3. Fixed: rules in `SurlServerOptions.Faults` were said to be numbered "`f1`, `f2` and so on"; the program has one rule, so it now says "from `f1`".
4. Fixed: "every exchange, which for HTTP is a connection, and of every event" reworded so the two things recorded read together and the definition of an exchange follows.
5. Left as is: that an HTTP exchange is a connection, and not a request, is not shown here, since every connection in these cases carries one request.
6. Left as is: the program retries after any `CurlException`, not only `RecvError`. The Discussion says it retries after a failure and claims nothing narrower.
