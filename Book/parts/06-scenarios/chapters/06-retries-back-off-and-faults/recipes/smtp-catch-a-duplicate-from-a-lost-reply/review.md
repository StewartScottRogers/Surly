<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-catch-a-duplicate-from-a-lost-reply
Verdict: accept with fixes
Checked against the pinned releases in `.rel/p23` (surl 0.1.16, curl 8.22.0 from Curl v0.4.0-preview.8) on windows, 2026-12-05: `lint.py` 0 findings, `verify.py` 5 of 5 cases pass in six runs in a row; also `recipe.yml`, `recipe.adoc`, `verified.yml`, the traces of a hand run with the cut at 319 and at 320, and `surl --aihelp control` and `testing`. `build.py` was not run, so the generated claims table and the rendered page do not yet show the added case or the new prose.

## Findings

All were minor and are fixed.

1. Truth (rubric 4): the Discussion said that with the cut after byte 319 "the first try never sends the message", but `cut-before` checked only the reply, the retry count and the search. **Added a case**, `cut-before-tries`, which reads that run's trace: the first try is cut after 319 bytes with nothing stored, the second stores the message and ends `250` and `221`. No existing case was changed. The sentence now says the server stores nothing in the first try.
2. Truth (rubric 5): "Only a reply lost after the message makes the duplicate" claimed more than two cut positions show. Now "Of the two cuts, only the one after the message makes the duplicate."
3. Truth (rubric 5): the dialogue was said to be the same length "on every connection". Now "in every try of this test".
4. Truth: "The first try ends without a reply" was inexact, since one byte of the reply is sent. Now "without a whole reply".
5. Refusals (rubric 7): the byte count depends on a CRAM-MD5 login, and the recipe did not say why. Added that `surl` does not offer `PLAIN` or `LOGIN` over unencrypted `smtp://` by default, why, and that `--allow-plaintext-auth` would offer them and change the dialogue.
6. Refusals (rubric 7): added why the control endpoint is off unless asked for, and that it is for tests only.
7. Options (rubric 6): the path of the SMTP URL, `/shop.example.com`, was not explained. Added that it is the name given in `EHLO` (seen in the trace).
8. Acronyms (rubric 9): spelled out POSIX and CRAM-MD5.

## Note, no change made

- `tries` and `cut-before-tries` depend on the order of lines in the trace. The server logs the first exchange's cut after the second has opened; `tries.sh` prints in trace order, so a much later cut line would reorder the output. It did not in six runs here. If either case turns out flaky on another platform, have `tries.sh` group its lines by try.
- Verified on windows only.
