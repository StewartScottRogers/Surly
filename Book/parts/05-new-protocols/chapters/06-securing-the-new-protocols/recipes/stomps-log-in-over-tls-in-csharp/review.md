<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: stomps-log-in-over-tls-in-csharp

Verdict: accept with fixes

Checked against `recipe.yml`, `recipe.adoc`, `program.cs`, `verified.yml`, the console recipe `stomps-log-in-over-tls`, `Book/REVIEW.md`, and a fresh `verify.py` run on windows on 2026-12-05 with `.rel/p26/env.sh` and the pinned packages Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8: verified.

## Findings

1. Fitness (1), fixed. The Problem asked for "a wrong password told from no password at all". The cases `wrong-password` and `no-login` and the Discussion show the opposite: both get the same refusal. The Problem now asks for "a refusal that does not say whether the password was wrong or missing", as the console recipe does.
2. Reader (8) and options (6), fixed. The Discussion did not say what `ListenUrls` and `RecordExchanges` do here. Both are now described. `RecordExchanges` is needed: in a scratch copy of the program without it, `WaitForEventAsync` threw `InvalidOperationException`.
3. Truth (5), fixed. "The server does not check a password that crosses the network readable" claimed more than `plain-refuses-the-password` proves. It now says that by default the server will not take such a password.
4. Reader (9), fixed. URL is now spelled out in the Discussion.
5. Truth (4), no change. The cases match only `Authentication failed`, while the Discussion quotes `STOMP server sent ERROR: Authentication failed`. A scratch run of `stomps alice wrong` printed that full text with code 67 `LoginDenied`, and the console recipe's `wrong-password` case asserts it.

No cases added or changed.
