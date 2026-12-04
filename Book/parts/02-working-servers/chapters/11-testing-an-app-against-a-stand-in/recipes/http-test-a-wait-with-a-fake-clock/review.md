<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-test-a-wait-with-a-fake-clock
Verdict: accept with fixes
Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (pins `.rel/p23`, .NET 11.0.100), with the package's README and XML documentation: lint 0 findings; `verify.py` on windows passed the 5 earlier cases before the fixes and 6 of 6 after them; `build.py` run.

## Findings
1. Fixed, case added (`longer-name`). The Discussion said the query's `Name` does not match "a file whose name only starts the same", but the only case near it uploaded `daily-old.csv`, which does not begin with `daily.csv`; a plain prefix match would have passed it. The new case uploads `/reports/daily.csv.bak`, gets 201, and the wait still times out with events recorded and none matching. The cases already there are unchanged.
2. Fixed. `wait.cs`: added the `longer-name` argument that the new case runs, and its line in the header comment. The output of the other cases is unchanged.
3. Fixed. Discussion: the `daily-old.csv` paragraph now names `daily.csv.bak` too.
4. Fixed. Rubric 6 and 7: the Discussion did not say why the login is Digest, or what is off by default. It now says `surl` takes no uploads without `--allow-uploads`, and by default refuses a login that sends the password readable over plain `http://`, loosened by `--allow-plaintext-auth`. Neither refusal has a case here; both rest on the `Surl.Api` README ("Nothing is looser than `surl`").
5. Fixed. The exit codes were not explained. Added: 0 when the report arrives; 1 when the wait ends without it, by the fake clock or by the guard.
6. Fixed. Rubric 5: "A wait the test forgets to advance would wait for ever" went beyond the 2 seconds the `no-advance` case watches; it now says such a wait has no fake time to end it. "Sees the first" now names `OperationCanceledException`, and "did not govern the wait" is now "did not end the wait".
7. Fixed. Rubric 9: spelled out Uniform Resource Locator (URL) and Greenwich Mean Time (GMT).
8. Left. "Or a folder above it" has no case; it rests on the cited documentation, which states the segment-prefix rule. The program's one query names a file, and the folder match is not part of the reader's problem.
