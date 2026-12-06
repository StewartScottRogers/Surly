<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-resolve-names-over-tls-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `call-by-name.cs` and `verified.yml`, and a run of `verify.py` on 2026-12-06 on windows with the newest `.rel/p*` pins (all 8 cases pass; the recipe reports `verified`). The recipe was read as new: nothing of the author's run or the earlier review's state was assumed, though its four earlier findings (one-call Solution, cases for the refusals, the unsupported "alone", why there is no default certificate) are each met now.

## Findings
1. Fitness, rubric 1 and 3: met. The Solution is one `curl` tool call with `--dns-over-tls` and `--cacert`, which is the whole Problem. The lookup and `--resolve` are kept as the way to tell a missing name from an untrusted server, and cases `resolver-not-in-zone`, `resolver-untrusted`, `not-in-zone` and `untrusted` back that.
2. Truth, rubric 4 to 7: every Discussion claim maps to a case (`no-certificate` for exit 58 and both option names, `self-signed` for the verify-then-`--insecure` pair, `untrusted` for exit 60, `lookup` for `NOERROR` and `127.0.0.1`). Options `--max-time`, `-s` and `-S` are explained but have no case of their own; that is acceptable, since they only bound and quiet the call. Refusal and its loosening option (`--self-signed`) are given.
3. Machine, rubric 12: case ids and claims are specific. One gap, left as is: `verified.yml` covers windows only. The error text in `resolver-not-in-zone`, `resolver-untrusted` and `self-signed` (`Could not resolve host`) is asserted as exact stdout; check it on Linux and macOS when those platforms verify.
4. Voice, rubric 10: no exclamation marks, "simply" or "just".

## Minor fixes made by the reviewer
- Rubric 9: spelled out "address (A) record" at first use in the Discussion; spelled out HTTPS in See Also; glossed `NOERROR` as "no error", beside the existing gloss of `NXDOMAIN`.
- No case was added or changed.
