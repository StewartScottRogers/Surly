<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-time-out-a-hanging-server-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md items 1 to 12, with recipe.yml, recipe.adoc, hang.cs and verified.yml read in full: Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11, dotnet 11.0.100, 5 of 5 cases pass on windows (verified.yml, 2026-12-05).

1. Fix made (item 4): the Discussion said the delay rule works "as `surl --fault delay;ms=10000` does". No case here runs that command line, so it was a guess. Removed the clause; the console sibling recipe is already in See Also.
2. Fix made (items 4 and 5): `Timeout` was described as applying "for every request the client sends". The cases time one request per scenario, so "every" had no case. Removed the phrase.
3. Fitness (items 1 to 3): the Problem is the reader's (a client must report a timeout, not hang) and the Solution does exactly that with the two options that matter, `Timeout` and a `SurlFault.Delay`. The untimed `ready.txt` fetch is not there to pass the test: it keeps the engine's cold start out of the stopwatch, and the Discussion says so.
4. Truth (items 4 to 7): the connect-only, no-limit, cancellation and retry paragraphs each have a case (`connect-timeout-is-not-enough`, `no-limit`, `cancel`, `retry-after-timeout`). The hold count of one in every scenario is shown by the `fault applied: 1` line in all five. Every option used (`Stage`, `Path`, `Times`, `RecordExchanges`, `Timeout`, `ConnectTimeout`) is explained as used here. No refusal is involved, so item 7 does not apply.
5. Open, left as is: the comparisons "as `curl -m` sets it", "as `curl --connect-timeout` does" and "as `curl --retry` counts it" rest on the console sibling recipe and curl's own behaviour, not on a case in this recipe. They are labelled as comparisons, not claims about this API, so I left them; the author may prefer to cite the sibling by link at the first one.
6. Open, left as is: the cold-start claim ("can take seconds on a busy machine") has no case; it comes from the earlier run recorded in the prior review (about 4 s on an idle machine). It explains program structure, not behaviour of either program, so it is acceptable.
7. Reader and voice (items 8 to 10): readable alone; HTTP is spelled out on first use; no exclamation marks, "simply" or "just".
8. Machine (items 11 and 12): the case ids and claims are specific (exit code, exception type, output text, hold count) and a port could implement from them.
