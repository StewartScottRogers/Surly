<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-resolve-names-over-tls
Verdict: send back
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml` and a run of `verify.py` on 2026-12-05 with the `.rel/p23` pins (surl 0.1.16, Curl v0.4.0-preview.8, curl 8.22.0) on windows: 8 of 8 cases pass. Probes outside the cases used the same binaries.

## Findings
1. Fitness, rubric 3: the Solution is not the simplest one the two programs offer. The case `dns-over-tls-resolver` shows that `curl --dns-over-tls 127.0.0.1:<port> --cacert server.pem http://api.example.test:<port>/status.txt` does the whole task in one call. The Solution instead shows a shell script that runs `curl` twice, parses the answer with `awk` and needs a POSIX shell. The script was written when `--dns-over-tls` ignored `--cacert` (the earlier self-review, finding 2); that limit is gone. To satisfy: make the one-call command the `solution` case and the generated Solution block. Then either drop the script and its two script cases, or keep it in the Discussion as the way to inspect the answer, with finding 2 met. Update the Problem, Solution sentence, `curl-options`, `exit-codes` and the comment above `fixtures` to match.
2. Truth, rubric 4 and 5: "The script is still the way when the test must see the answer itself, to tell a name the zone does not hold from a lookup that failed" has no case. Probed: with `--dns-over-tls`, both `old-api.example.test` with `--cacert` and `api.example.test` without it exit `6` with `Could not resolve host`. To satisfy: add a case for each, or remove the sentence. The same applies to "It trusts `--cacert` as the transfer does", where only the success half has a case.
3. Truth, rubric 4: "`--dns-transport tls` makes the `dns://` listener DoT alone" has no case for "alone". Probed: `curl --dns-transport tcp dns://127.0.0.1:<port>/api.example.test` against this listener exits `56` (connection reset) on windows. To satisfy: add that case (and `56` to `exit-codes`), checking the code on all three platforms, or drop "alone".
4. Reader, rubric 7: the refusal of `--dns-transport tcp,tls` on one port is explained, but not what to do to serve both. To satisfy: say how, with a case, or say that this recipe serves DoT only and point to `dns-look-up-a-name` for plain queries. The untrusted-certificate refusal is adequately answered by `--cacert`.

## Minor fixes made by the reviewer
- Spelled out on first use in `recipe.adoc`: HTTP, POSIX, SOA, NS, TCP, URL, TTL; glossed `NXDOMAIN` as "no such name".
- Cited `rfc7858` (DNS over TLS, already in the bibliography) beside the framing sentence and in See Also, and added it to `references` in `recipe.yml`.
- No case was added or changed.
