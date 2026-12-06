<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-count-the-faults-that-fired

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), with `python3 Book/build/verify.py surl-count-the-faults-that-fired` run on the newest pin (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11, dotnet 11.0.100, windows): verified, 3 of 3 cases pass. This replaces the earlier review, which was written against older local builds.

1. Fitness: the Problem is the reader's (a test passes without proving each fault was met) and the Solution answers it exactly: count `FaultApplied` events per rule, fail on zero. The simplest route the API offers; no option exists only to pass the test. Accept.
2. Truth, minor fix made: the `f2` bullet said the delay holds "every request under `/slow`". Only one request is tested. Reworded to "a request", with the true statement that the rule has no `Times`, so it stays in force (case `solution` shows `remaining no limit`).
3. Truth, minor fix made: the `f3` bullet stated the reply `530` as fact. No case shows it; the client only sees `LoginDenied`. Reworded to say what the case proves and to cite <<rfc959>> for `530` as the defined reply.
4. Truth, left as is: `Item` is described as "the rule written as `surl --fault` takes it". The cases show the string, not that `surl --fault` accepts it. Low risk; a later revision could add a case or soften the sentence.
5. Truth, left as is: `AllowPlaintextAuthentication = true` is explained, but the Discussion does not say the server refuses plaintext passwords by default or why, and no case shows the refusal (item 7). Acceptable here because the refusal is not this recipe's subject; a one-sentence pointer to a recipe that covers it would help.
6. Reader: acronyms are spelled out (HTTP, FTP); `RecvError` and `LoginDenied` are API names. Cross-references in See Also are pointers only and all three keys exist. Voice is plain; no exclamation marks, "simply" or "just".
7. Machine: case ids (`solution`, `rule-never-fired`, `what-each-event-says`) and claims give exact stdout and exit codes, enough for a port to implement without the prose. The Problem sentence is enough for an index search.

No cases were changed or added.
