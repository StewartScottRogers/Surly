<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-retry-after-a-refused-login-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12: recipe.yml (13 cases), recipe.adoc, retry-login.cs and verified.yml (verified 2026-12-05, all 13 cases pass, Windows only). I did not re-run verify.py; verified.yml is current and the program matches the case claims.

1. Fixed (item 4): the Discussion said the rule refuses a login "whatever the password". No case proves that, and the wrong-password cases show the server judges the password before the rule. Now: "refuses one login that has the right password, once".
2. Fixed (item 5): "as every password over plain `ftp://` is" claimed more than the test showed. Now "as a password over plain `ftp://` is".
3. Fixed (item 7): the refusal of a clear password without `--allow-plaintext-auth` was shown but not explained. Added why it is the default (anyone watching the network could read it) and which option loosens it.
4. Fixed (item 9): "ID" and "URL" were not spelled out; both are now expanded on first use.
5. Not fixed, for the author (item 4, minor): the sentence on `SURL_MCP_ROOT` and `CURL_MCP_ROOT` confining each host to the folder has no case. It describes the program's setup, not a proven claim; either drop it or add a case.
6. Not fixed (item 1, minor): the Problem is two sentences and long for a search hit; the first sentence alone ("refused login, retry") would carry the index.

No cases were changed or added. Fitness, voice (no exclamation marks, "simply" or "just") and the machine-readable case ids are sound.
