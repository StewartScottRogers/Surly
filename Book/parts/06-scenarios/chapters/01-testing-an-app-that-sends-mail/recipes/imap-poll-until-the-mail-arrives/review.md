<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-poll-until-the-mail-arrives

Verdict: send back

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, and the pins in `.rel/p26` (surl 0.1.16, curl 8.23.0 from Surly.Curl 0.4.0-preview.11) on windows: lint 0 findings, verify 6 of 6 cases pass after the fixes below, `build.py --only` renders. I also ran a `-v` probe of the same search against a two-message mailbox. Not run on Linux or macOS.

## Findings

1. **The numbers are not unique identifiers (UIDs).** `curl` sends a plain `SEARCH` for `INBOX?SUBJECT...` (trace: `> A004 SEARCH SUBJECT "Reset your password"`), and a plain `SEARCH` answers message sequence numbers. With two matching messages it answered `* SEARCH 1 2`. After message 1 was deleted and expunged, the same URL answered `* SEARCH 1`, while `-X 'UID SEARCH SUBJECT "Reset your password"'` answered `* SEARCH 2`. The Discussion ("each matching unique identifier (UID)", "stops with the UID"), the `echo "found: UID ..."` line in `wait-for-mail.sh`, and the claims and expected output of `solution` and `arrives-later` are all wrong. They pass only because the two numbers are equal in a fresh mailbox. A reader who passes that number to a `;UID=` URL can fetch the wrong message or none.
   To satisfy, choose one:
   - Report it as a message number: change the script's output to `found: message ...`, update both cases' claims and `stdout`, and rewrite the two Discussion sentences. A `;MAILINDEX=` URL takes this number, if the recipe wants to mention it and cases it.
   - Keep UIDs: have the script run `UID SEARCH` with `-X`, add `-X` to `curl-options`, and add a case where the UID and the sequence number differ.

2. **The deadline has no per-search limit.** `wait-for-mail.sh` calls `curl` without `-m` (`--max-time`), so a server that accepts the connection and then stalls holds one try far past the intended deadline. The Problem asks for a deadline. I qualified the sentence in the Discussion. To satisfy: add `-m` with a small number of seconds to the script's `curl`, list it in `curl-options`, and say what it does and that the loop then exits with `curl`'s timeout code (28). Or keep the qualification and say why the limit is left out.

3. **The citation may not cover the answer shown.** The recipe cites RFC (Request for Comments) 9051, which is IMAP version 4rev2, where `SEARCH` is answered with `ESEARCH`. This `surl` greets as `IMAP4rev1` and answers `* SEARCH`, the form RFC 3501 defines. RFC 3501 is not in the bibliography. To satisfy: add it under its own key and cite it for the `* SEARCH` answer. I did not re-read either document for this finding.

## Fixed by this review

4. Spelled out Portable Operating System Interface (POSIX) and Uniform Resource Locator (URL) on first use in the prose.
5. Explained the two things in `slow-app.sh` that the Discussion skipped: `-s`, and the `/example.com` URL path (the name `curl` greets the server with).
6. "Ten tries a second apart wait about ten seconds" became at least nine seconds (nine pauses) plus the search time. "Fails in bounded time" now holds only while the server answers (see finding 2).
7. "A failure that waiting cannot cure ends the loop at once" became "A `curl` failure ends the loop at once": the script exits on every `curl` error, including ones that waiting might cure.

## Case added

8. Added `retry-does-not-wait` to `recipe.yml`, and `--retry` to `curl-options`, because the `--retry` sentence in the Discussion had no case. It searches carol's empty INBOX with `--retry 3` and gets one `* SEARCH` and exit 0. It passes. The existing cases are unchanged.
