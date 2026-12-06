<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-point-a-client-at-a-test-zone-in-csharp
Verdict: accept with fixes
Checked against REVIEW.md (rubric items 1-12), with recipe.yml, recipe.adoc, point-at-zone.cs and verified.yml read; verified.yml shows 4 of 4 cases passing on windows today (2026-12-06) at Surl.Api 0.1.16 and Curl.Api 0.4.0-preview.11. I did not re-run verify.py.

1. Fixed (minor, rubric 9): the Discussion used SOA, NS and A without spelling them out. Now "start-of-authority (SOA) and name-server (NS) records and one address (A) record". DNS, DoH and TLS were already spelled out.
2. No change needed (rubric 1-3): the Problem is the reader's, and the Solution is the smallest set of options that works. Each option (`ListenUrls`, `SelfSigned`, `--dns-transport https`, `DohUrl`, trust blob) is exercised by a case; removing `DohUrl` or the trust turns the solution into the `no-doh` and `untrusted` failures.
3. No change needed (rubric 4-7): every Discussion claim maps to a case (`solution`, `not-in-zone`, `no-doh`, `untrusted`). The `SelfSigned` loosening is named as a loosening and why. Not a case but a plain restatement of the program: the ten-second `Timeout`; it is stated as what it does here.
4. Observation, no action (rubric 5): "knows nothing of the test zone" for `no-doh` depends on the machine's resolver not answering `example.test`. The name is under the reserved `.test` top-level domain, so this is safe in practice.
5. No change needed (rubric 8, 10, 11, 12): the recipe reads alone, the See Also keys all exist, the bibliography keys resolve, the voice is plain with no exclamation marks, "simply" or "just", and the case ids and claims are specific enough for a port to implement from.
