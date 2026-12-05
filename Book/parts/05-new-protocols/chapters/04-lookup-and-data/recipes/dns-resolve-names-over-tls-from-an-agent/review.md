<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-resolve-names-over-tls-from-an-agent
Verdict: send back
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `call-by-name.cs`, `verified.yml`, and runs of `lint.py` (0 findings) and `verify.py` (5 of 5 cases pass) on 2026-12-05 on windows with the `.rel/p23` pins (surl and surl-mcp 0.1.16, Curl and curl-mcp v0.4.0-preview.8), after the fixes below. Probes outside the cases used the pinned `surl` and `curl` programs, not the MCP hosts.

## Findings
1. Fitness, rubric 3: the Solution is not the simplest one the two programs offer. The case `own-resolver` shows that one `curl` tool call with `--dns-over-tls` and `--cacert` resolves the name at the test server and makes the request, which is the whole Problem. The Solution instead makes two calls, parses JSON and passes the address back with `--resolve`. To satisfy: make the one-call path the `solution` case, keep the lookup and `--resolve` as the way to see the answer (its own case, with finding 2 met), and update the Problem, the Solution sentence, the claims, the program's header comment and its default branch to match.
2. Truth, rubric 4 and 5: "The lookup and `--resolve` are still the way when the agent must see the answer itself" gives no reason that a case shows, and "It trusts `--cacert` as the transfer does" has a case for success only. Probed: with `--dns-over-tls`, both `old-api.example.test` with `--cacert` and `api.example.test` without it exit `6`, `Could not resolve host`, so the one-call path cannot tell a missing name from an untrusted server. To satisfy: add a case for each and say that, or remove the claims.
3. Truth, rubric 4: "`--dns-transport tls` makes the `dns://` listener DoT alone" has no case for "alone". Probed: `curl --dns-transport tcp` against this listener exits `56`, connection reset, on windows. To satisfy: add that case (and `56` to `exit-codes`), checking the code on all three platforms, or drop "alone".
4. Reader, rubric 7: the refusal to start without a certificate gives its exit code, but not why there is no default certificate or which option would loosen it. To satisfy: say why, and name `--self-signed` if it applies to this listener, with what the client then has to do to trust it, backed by a case or a citation.

## Minor fixes made by the reviewer
- Spelled out on first use in `recipe.adoc`: HTTP, URL, SOA, NS, JSON; glossed `NXDOMAIN` as "no such name".
- Cited `rfc7858` (DNS over TLS, already in the bibliography) beside the framing sentence and in See Also, and added it to `references` in `recipe.yml`.
- No case was added or changed.
