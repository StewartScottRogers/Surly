<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: gophers-serve-a-gopher-menu-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, recipe.yml (6 cases), recipe.adoc and verified.yml (status verified, all six cases pass, surl 0.1.18, curl 8.23.0, windows only, 2026-12-09). verify.py was not re-run.

Minor fixes made (all in recipe.adoc; no case changed):

1. Removed "serves the same type 0 and type 1 lines as for gopher://": no case shows type 1. Replaced with a restatement of the solution case (type 0 item with selector, host, port).
2. Removed "without it there is no menu to fetch": no case runs without `--list-directories`. The sentence now says only what the Solution shows.
3. Removed "as in the plain Gopher recipe" (a prerequisite-style reference; rubric 8).
4. Removed "a client must then fetch with -k" for `--self-signed`: no case uses `--self-signed`; only the message text names it.
5. Explained `-S`, used in three cases but absent from the Discussion (rubric 6).
6. Added a reason for the 58 refusal (rubric 7): no certificate means no TLS handshake. This restates the case's message; it is not a new claim about the default.

Remaining findings, not fixed (they touch recipe.yml):

7. `curl-options` omits `-S`, which three cases use. Add it.
8. `exit-codes` lists 2, which no case produces and the Discussion never mentions. Drop it, or add a case.
9. Optional extra cases: `--self-signed` with `-k`, and no `--list-directories`. Neither is needed to accept.
10. Verified on windows only; Linux and macOS statuses are absent.

Fitness, voice, acronyms (TLS, TCP, HTTP spelled out) and the Problem sentence are fine.
