<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: xmpp-watch-a-login-from-an-agent
Verdict: accept with fixes
Checked recipe.yml, recipe.adoc, watch-login.cs and verified.yml against Book/REVIEW.md, `surl --help` (0.1.16) and hand runs of `surl` with `curl`; `verify.py` under `.rel/p26/env.sh` (Surl 0.1.16, Curl 0.4.0-preview.11, win-x64) on 2026-12-05 reports `verified`, 6 of 6 cases on windows. `Book/build/packages.yml` still pins Curl 0.4.0-preview.8, and verified.yml records `curl-mcp: 0.4.0.0`, which does not say which preview ran. Linux and macOS were not run.

## Findings
1. Fixed (rubric 9): Model Context Protocol (MCP), Uniform Resource Locator (URL), Salted Challenge Response Authentication Mechanism (SCRAM) and Secure Hash Algorithm (SHA-256) are now spelled out. The Solution sentence now names `surl-mcp` and `curl-mcp`.
2. Fixed (rubric 7): the STARTTLS requirement now says why it is the default and names `--allow-plaintext-auth` as the loosening. No case here shows either; the option's effect on `xmpp` is tested in `xmpp-require-tls-before-login-from-an-agent`. The ANONYMOUS refusal now says it is a login with no credentials.
3. Fixed (rubric 4): removed "`surl` warns at start while `--auth` is given". The warning does appear in a hand run, but no case here tests it.
4. Fixed (rubric 5): "`wait_for_event` ... makes sure the login is over" claimed more than the program checks, since it ignores a timeout. The sentence now says it waits at most ten seconds.
5. Fixed: "the case above" for the run without `--auth` now says "as in the Solution".
6. Left, no change needed to the cases: the Discussion names no loosening for the ANONYMOUS refusal. In a hand run with `--allow-anonymous`, `surl` 0.1.16 listed ANONYMOUS among its mechanisms, `curl` chose it, and `surl` answered `invalid-mechanism` (`curl` exit 67). This looks like a fault in one of the two programs, not in this recipe. It is not filed; the verifier or the author should judge it.
7. Left: the Problem speaks of the reader's chat client, and the recipe has the `curl` tool stand in for it. The Discussion says the client is the `curl` tool, which is enough.

No case was added or changed.
