<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-download-many-files-in-parallel-in-csharp

Verdict: accept with fixes

Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 on dotnet 11.0.100 (p26 environment), windows, 2026-12-05: `verify.py` on this recipe, run before and again after the fixes, verified, 6 of 6 cases pass; `lint.py` on this recipe after the fixes, 0 findings; `build.py --only` after the fixes, rendered. The two defaults the Discussion states (`MaxConnectionsPerAddress` 100, `MaxConnectionsPerHost` 0, no limit) match the XML documentation in those two packages.

## Findings

1. Fixed. The Discussion did not say why the server refuses a connection past the limit, or which setting would let more in (rubric 7). It now says both.
2. Fixed. `ListenUrls`, with its address `http://127.0.0.1:0`, was used and not explained (rubric 6). The Discussion now says what it does here and where the port is read back.
3. Fixed. "Fifty requests started together open as many connections as they can" had no case: the uncapped run prints no connection count. The sentence now stops at "0, means no limit".
4. Fixed. "The first request in a process sets up the engine and takes a few seconds" stated a duration no case measures. The duration is gone from the Discussion and from the matching comment in `parallel.cs`; the Discussion now names `warm-up.txt` as the file that first request fetches. The generated blocks were rebuilt.
5. Left. The claim of case `no-cap` says the client opens a connection for each concurrent request. The case proves the 503s and the missing files, not that part. A later revision can print the connection count for the uncapped run and check it, or narrow the claim.
6. Left. The claim of case `a-503-does-not-throw` says every refused request comes back as a `CurlResponse`, but its pattern also matches a run with no 503 at all, or one whose counts do not add to 50. Someone porting from the cases alone needs `no-cap` beside it to know a 503 occurred (rubric 12). A later revision can require a non-zero 503 count in this case.

No case was added or changed. Both findings left open need a change to an existing case or to what the program prints for it, which a reviewer may not make, and neither makes a statement in the Discussion untrue.
