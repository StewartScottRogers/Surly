<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: signalrs-log-in-to-a-hub
Verdict: accept with fixes
Checked on 2026-12-05 against Surl v0.1.16 and Curl v0.4.0-preview.11 (`.rel/p26`) on Windows: `verify.py` passes 10 of 10 cases (the author's 8 and 2 added here), `lint.py` reports 0 findings, and `build.py --only signalrs-log-in-to-a-hub` renders.

## Findings

1. Truth (4, 5), fixed: the Discussion said `surl` refuses to check a password over plain `signalr://`, but only the right password had a case. **Added case** `plain-wrong-password` (a wrong password gets the same 403) and one clause in the Discussion saying so. A hand probe also saw 403 for an unknown user over plain; the recipe does not claim it.
2. Truth (4) and Machine/Reader (7), fixed: `--allow-anonymous` was named as the condition for the refusal, with no case and no word on what it loosens. **Added server** `anonymous` (`{{port4}}`), **added case** `anonymous-option-loosens` and `--allow-anonymous` in `surl-options`. The Discussion now says what that case shows: over plain `signalr://`, a client with no login is accepted. It was not tried over `signalrs://`.
3. Reader (9), fixed: HTTP was not spelled out. It now reads "Hypertext Transfer Protocol (HTTP)" on first use in the Discussion.
4. Truth (6), fixed: the Discussion explained `-s` and `-S` together, but the Solution command has only `-s`. It now says the commands that show a refusal add `-S`.
5. Reader (10), fixed: "the one message sent after the handshake" now says "the SignalR handshake", since no handshake had been mentioned.
6. Note, no change: "never sends the login" for an untrusted certificate is not observed directly. It follows from exit 60 in `untrusted-certificate`, because the certificate check fails before any HTTP request.
7. Not covered: Linux and macOS were not run. `verified.yml` lists `windows` only.

The author's eight cases are unchanged. The edits are in `recipe.yml` (the additions in findings 1 and 2, and the server comment) and `recipe.adoc` (findings 1 to 5). `verified.yml` was rewritten by `verify.py`.
