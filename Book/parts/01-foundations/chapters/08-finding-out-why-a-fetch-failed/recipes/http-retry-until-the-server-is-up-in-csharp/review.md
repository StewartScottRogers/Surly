<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-until-the-server-is-up-in-csharp
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, recipe.yml, recipe.adoc, wait-for-server.cs and verified.yml; `lint.py` (0 findings), `verify.py` (3 of 3 cases pass) and `build.py --only` run on 2026-12-03 on windows, with the `.rel/p23` pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100), before and after the fixes (`build.py` after only).

## Findings
1. Fixed. The Discussion said the program's retry policy was "the same as `curl --retry 9 --retry-connrefused --retry-delay 1`". No case here runs that command, and the two differ: the program retries only `CouldntConnect`, while `curl --retry` also retries the failures `curl` counts as transient (see `http-retry-until-the-server-is-up`). The comparison is removed; See Also still points to the console recipe. The sentence about the waits and the limit now says only that the program makes one `SendAsync` call for each attempt it prints.
2. Fixed. The Discussion said the first request in a process starts the curl engine, "which can take seconds on a busy machine". No case proves it. The sentence now gives only what the program's structure guarantees: counting from the refusal means a slow first request cannot find the server already up. The code comment, which explains the same design choice, is unchanged.
3. Fixed. "URL" was not spelled out on first use; it now reads "Uniform Resource Locator (URL)".

No case was added or changed. The program was not changed.
