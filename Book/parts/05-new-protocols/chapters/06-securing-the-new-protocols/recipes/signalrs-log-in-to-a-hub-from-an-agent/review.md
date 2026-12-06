<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: signalrs-log-in-to-a-hub-from-an-agent
Verdict: accept with fixes
Checked on 2026-12-05 on Windows against surl-mcp 0.1.16 with curl-mcp 0.4.0-preview.11 (`.rel/p26`, the newest pins) and with curl-mcp 0.4.0-preview.8 (`.rel/p23`, the version `packages.yml` names, run with `--no-write`): `verify.py` passes 10 of 10 cases (the author's 8 and 2 added here) on both, `lint.py` reports 0 findings, and `build.py --only signalrs-log-in-to-a-hub-from-an-agent` renders.

## Findings

1. Truth (4) and Fitness (3), fixed: the Discussion said `curl-mcp`'s `transfer` tool has no field for a login, a certificate to trust or a message to send. The last two are false: on both pins `tools/list` shows `caFile` and `body`, and a hand probe called `Echo` over `signalrs` with `transfer`, the login given as an `Authorization` header or in the URL. The sentence now says only that it has no field for a user name and password, which `tools/list` confirms. The `curl` tool with `-u` is still the plainer way, so the program is unchanged on this point.
2. Truth (4, 5), fixed: the Discussion said the server does not check a password over plain `signalr`, but only the right password had a case. **Added case** `plain-wrong-password` (a wrong password gets the same 403) and a clause saying so.
3. Server refusals (7), fixed: nothing said which option changes the refusal of a client with no login. **Added case** `anonymous-option-loosens` (`signalrs none anonymous`), and in `program.cs` an `anonymous` word that adds `--allow-anonymous`, with its comment lines. The existing cases run as before. The Discussion says what the case shows: over `signalrs`, a client with no login calls `Echo`.
4. Fitness (1), fixed: the Problem asks to see the refusal without a login and the acceptance with one, but the Solution block runs only the accepted login. The Solution text now gives the `signalrs none` command for the refusal.
5. Reader (9), fixed: HTTP and JSON were not spelled out. Both are now, on first use.
6. Truth (4), fixed: "answers a `server_id` with `bound_urls`" now says only what the program uses, `bound_urls`.
7. Note, no change: "never sends the login" for an untrusted certificate is not observed directly. It follows from exit 60 in `untrusted-certificate`, because the certificate check fails before any HTTP request.
8. Note, no change: the refusal cases match `HTTP status 401` or `403`. The full sentence the Discussion quotes, `The negotiate request failed with HTTP status 401.`, was seen in the hand probe.
9. Note, no change: `mcp.json` names curl-mcp 0.4.0-preview.8, while `verified.yml` was written from the preview.11 run and records only `0.4.0.0`.
10. Not covered: Linux and macOS were not run. `verified.yml` lists `windows` only.

The author's eight cases are unchanged. The edits are in `recipe.yml` (the two added cases), `program.cs` (finding 3) and `recipe.adoc` (findings 1 to 6). `verified.yml` was rewritten by `verify.py`.
