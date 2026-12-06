<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-mail-from-a-libcurl-port
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `sendmail.cs` and `verified.yml` (11 of 11 cases pass), with a fresh `python3 Book/build/verify.py smtp-send-mail-from-a-libcurl-port` on windows, 2026-12-06 against the newest `.rel/p*` pins (surl 0.1.16, curl 8.23.0, Surly.Libcurl 0.4.0-preview.11, dotnet 11.0.100). I also summed the five payload lines by hand: 123 bytes, plus the 3-byte end-of-message line is 126.

## Findings

1. The earlier send-back is resolved. The byte count (123 handed over, 126 reported), the call count (five reads that return a line, a sixth that returns 0), the no-login, CRAM-MD5-only and PLAIN refusals, and the loosening options (`--allow-plaintext-auth`, `--allow-anonymous`) each now have a case, and the unproven "delivery can take a moment" claim is gone.
2. Rubric 4: "which keeps the password off the wire" had no case and no citation. Removed the clause (fixed).
3. Rubric 5: "so `surl` relays for no one" was broader than the one refused recipient the case proves. Reworded to name the case's recipient, `zed@elsewhere.org` (fixed).
4. Rubric 9: `EHLO` was not explained. Added that it is the Extended Simple Mail Transfer Protocol greeting command (fixed).
5. Rubric 3, no change: the `--retry` options exist to bound a wait that the run did not need, since delivery precedes the program's exit. The Discussion says they apply "in case message 1 is not there yet", which is honest, so it stands.

## Minor fixes made by the reviewer

- The three edits in findings 2 to 4, all in `recipe.adoc`.

No case was added or changed. The C listing is not compiled by verify and was checked by reading only.
