<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-abort-from-a-progress-callback
Verdict: send back
Checked against surl 0.1.16, Surly.Libcurl 0.4.0-preview.8 and dotnet 11.0.100 on Windows (`verify.py`: verified, 6 of 6 cases), plus two probes outside the recipe: a copy of `fetch.cs` with `CURLOPT_VERBOSE` and a line per callback, and upstream libcurl 8.22.0 (the MSYS2 `libcurl-4.dll`, driven from Python with the same callback test) against the same fault rule.

## Findings

1. **The claim of libcurl behaviour during the hold is false (rubric 4 and 5; the Problem asks for a port that stops "the same way").** Upstream libcurl gives up with `giving up after 2 s with 0 of 1000000 bytes`, result 42. The port gives `with 0 of 0 bytes`. The port sends `SIZE slow.bin` and gets `213 1000000` before `RETR`, yet its callback gets `dltotal` 0 until the `150` reply to `RETR`; upstream passes the size to the callback during the hold. So two statements are wrong: the Discussion's "nothing expected yet either, since the size comes with that answer" (the size has already come, in the answer to `SIZE`), and the `called-during-the-hold` claim "As in libcurl ... with 0 of 0 bytes". The `solution` case also requires `0 of 0 bytes`, so it pins the difference. The error code and exit status, 42, match.
   To satisfy: the author judges this as a Curl port difference, to be recorded through `Factory/Faults.yml` and `verify.py --program-tasks`, and then either (a) writes `solution` and `called-during-the-hold` to libcurl's `0 of 1000000 bytes`, leaving the recipe broken until Curl is fixed, or (b) keeps the observed `0 of 0`, removes "As in libcurl" from that claim, and says in the Discussion that libcurl reports the 1,000,000 bytes expected and the port does not yet. The reason given about the size must go in either case.
2. **`CURLOPT_TIMEOUT` has no case (rubric 4).** "or bound the whole transfer with `CURLOPT_TIMEOUT`" is cited but never run, and `fetch.cs` does not set it. To satisfy: remove the clause, or add a case that sets a timeout shorter than the hold and claims its exit code.
3. **"About once a second" is wider than its case (rubric 5).** `called-during-the-hold` proves at least one call 2 s or more into the transfer, not a rate. The probe did show calls at 0.54, 1.54, 2.54 and 3.55 s. To satisfy: say only that the callback is also called while the server holds the download, or add a case that counts the calls.
4. **`called-during-the-hold` adds little to `solution` (rubric 12).** Same arguments, same exit, and its pattern is the first line of the `solution` pattern. Not a reason to send back; the author may leave it.
5. The two start-up warnings (`--allow-anonymous`, `--fault`) have no case. No change asked.
6. The C listing is not compiled by `verify.py`, and was not compiled here (no `gcc` found). The upstream probe in finding 1 reproduces its callback test, not the listing itself.

## Minor fixes made

* `recipe.adoc`: "however short the limit" became "although the limit is 1 second". Only a limit of 1 s is run with the switch left alone (`noprogress-left-on`).

No case was added or changed.
