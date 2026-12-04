<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-see-exactly-what-an-app-sent

Verdict: accept with fixes

Checked against surl 0.1.16 and curl 8.22.0 (`.rel/p23`) on Windows, 2026-12-04: `Book/REVIEW.md`; after the fixes below, `lint.py` 0 findings, `verify.py` on this key verified with 9 of 9 cases, `build.py --only` on this key clean; `run.sh` and `run.ps1` (under PowerShell 7) each run in a scratch folder on other ports, both exit 0 and print the Solution's output; hand probes with body lines of every length from 1 to 199 bytes and one of 2000, body lines made to look like trace lines, lines starting with a dot, non-ASCII bytes and a tab, a refused recipient, a send without `--crlf`, and a fetch of a missing message.

## Findings

All fixed by the reviewer.

1. **The trace does not show every byte as sent, and the Discussion did not say so.** In the probe, each byte of an accented letter and a tab showed as a dot, and a body line starting with a dot showed with two. A reader looking for what the app sent could blame the app for either. Added to the Discussion in `recipe.adoc`, with ASCII spelled out and <<rfc5321>> cited for the added dot. Rubric 5.
2. **Added a missing case, `wire-not-text`,** at the end of `recipe.yml`, to hold finding 1: it sends a two-line message from standard input with an accented Subject and a line starting with a dot. The case checks the accented bytes and the dot; the tab was seen only in the probe and the Discussion's "any other byte" covers it. It comes after `fixed`, so no earlier case reads its exchange.
3. **"The error a missing message gives" had no case.** Added the missing case `missing-message-is-an-error` (exit 21) to `recipe.yml`, and said the exit code in the Discussion. Rubric 4.
4. The Discussion named `-X` only for `STATUS`. It now shows `-X "FETCH 1 FLAGS"` too. Rubric 6.

No existing case was changed. `verify.py` rewrote `verified.yml`; `build.py` rewrote the generated files.

Checked and sound: the four findings of the earlier review that were left to the author are satisfied. The Solution block sends and then reads the trace. Every probed line length came out of `dialogue.sh` whole; the only differences from the file sent were those in finding 1. A trace with no SMTP exchange gets its own message and exit 1. The `Received:` date is matched by the pattern. A refused recipient shows in the dialogue as `550 5.7.1 Relaying denied`. Without `--crlf` the send was still answered 250, but the whole message arrived as one line, which bears out "the line ends mail needs".
