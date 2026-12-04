<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-download-many-files-in-parallel-in-csharp

Verdict: accept with fixes

Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 on dotnet 11.0.100 (p23 pins), windows, 2026-12-03: `lint.py` 0 findings; `verify.py` on this recipe, run before and again after the fixes, verified, 6 of 6 cases pass. The run under parallel load that task 0011 reports was not repeated.

## Change of claim, task 0011

The solution case used to claim that a client cap equal to the server's limit (8) gets all fifty files. The author lane found that it did not hold: 47 of 50 with three 503s, also on an idle machine. The claim is now a cap of 4 under a limit of 8, all fifty whole over exactly four connections. The new case `equal-cap-opens-more` shows that at a cap of 8 the server serves more than eight connections. The change answers the Problem as stated and the cases bear it out.

## Findings

1. Fixed. The Discussion stated the cause of the 503 at an equal cap as fact, and said it happens "more often on a busy machine". No case proves either. The explanation is now marked as an inference and the frequency remark is gone.
2. Fixed. "It exits `22` unless all fifty arrived whole" was untrue of the `equal` case, which exits `0` whatever the statuses. The Discussion now says so, and the comparison with `curl -f` is limited to a `503`.
3. Fixed. "A cap under the server's limit asks only for what the server will give" was wider than the test: only a cap of 4 is proved, and task 0011's log reports that caps of 6 and 7 also opened extra connections. It now names the cap of 4 under the limit of 8.
4. Fixed. The comment at the head of `parallel.cs` said the files are saved under `out/`; it now says `out-<case>/`. The generated blocks were rebuilt.
5. Left. The claim of case `no-cap` says the client opens a connection for each concurrent request. The program prints no connection count when there is no cap, so the case proves the 503s and the missing files but not that part. A reviewer may not change the case. A later revision can print the count and add a case for it, or narrow the claim.

No case was added or changed. Whether the connection replacement at caps near the limit is a fault in the Curl port is still the author's pending decision (task 0011's log); the recipe says only "with these releases", which is right until that is settled.
