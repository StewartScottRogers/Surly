<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-see-exactly-what-an-app-sent

Verdict: send back

Checked against surl 0.1.16 and curl 8.22.0 (`.rel/p23`) on Windows, 2026-12-04: `Book/REVIEW.md`; `lint.py` 0 findings; `verify.py` on this key verified, 6 of 6 cases; `build.py --only` on this key clean; `run.sh` run in a scratch folder on other ports (exit 1); a hand probe with no send, with a message holding a long Subject line and a line starting with a dot, and with a refused recipient. `run.ps1` was read, not run.

## Findings

To be fixed by the author:

1. **The Solution's commands do not produce the Solution's output.** The generated block starts `surl` and at once runs `sh dialogue.sh smtp.trace "MAIL FROM"`. Nothing in it sends mail; `order.eml` is created and never used. The printed dialogue comes from case `app-sees-success`, which `verify.py` runs first and the block leaves out. The shipped `run.sh`, run as written, printed `exchange  has not ended` and exited 1. Because of `set -e` it also never reached `kill`, and left `surl` running. `run.ps1` has the same missing send. "Let the app send" and "the first case below" do not repair a script and an output block that cannot happen. Rubric 1. To satisfy: the `solution` case sends the notice and then reads the trace (or `app-sees-success` becomes part of it), so the generated block, `run.sh` and `run.ps1` run alone and print what the block shows. This changes a case, so the reviewer did not do it.
2. **A long line is printed as several.** `--trace-ascii` breaks a line after 64 bytes, and `dialogue.sh` prefixes each piece as if it were a protocol line. The probe's Subject came out as `C: Subject: A rather long subject line that goes well past sixty fo` followed by `C: ur characters of text in one line`. A reader looking for what the app sent would conclude the app broke the header. Real mail often has lines this long, and a long `RCPT TO` address would be split the same way, so `grep` for it would miss. The script's own comment says "one line per protocol line", which is false. To satisfy: join the pieces (the hexadecimal offsets show which piece continues the one before: it starts 64 past it, with no line end between), or say plainly in the script comment and the Discussion that lines over 64 bytes are shown in pieces; either way add a case with a line longer than 64 bytes. No case was added by this review, since the right claim depends on which the author chooses.
3. **With no SMTP exchange in the trace, the error misleads.** `n` is empty, the script waits 10 seconds and says `exchange  has not ended`. A reader whose app never connected, a likely cause of missing mail, is told something else. To satisfy: test for an empty `n` and say that the trace holds no SMTP exchange; a case or a Discussion sentence backed by one.
4. **Two claims have no case.** "Delivery is asynchronous" has neither case nor citation. "A `Received:` line naming `shop.example.com` and the time": the pattern in `stored-adds-headers` accepts any text after `ESMTPA;`, so the time is not checked. To satisfy: cite or drop the first; drop "and the time", or add a case whose pattern matches a date.

Fixed by the reviewer, in `recipe.adoc` only:

5. "`--trace-ascii` writes every byte of every exchange" contradicted the later `****`. It now says "the bytes of every exchange ... except what a login carries". The comment above `servers:` in `recipe.yml` still says "every byte"; the author should change it with the other edits.
6. Spelled out Portable Operating System Interface (POSIX), Uniform Resource Locator (URL) and Challenge-Response Authentication Mechanism with Message Digest 5 (CRAM-MD5). Rubric 9.
7. Said in the Discussion that the trace carries a line longer than 64 bytes over onto the next, and replaced "prints the dialogue a line at a time" with "as the trace lays it out". This stops the prose overstating; it does not close finding 2. The 64-byte break was seen in the hand probe and has no case yet.

No case was changed or added. `verify.py` rewrote `verified.yml`; `build.py` rewrote the generated files.

Checked and sound: the six cases pass; the login's password did not appear in the probe's trace; a refused recipient shows in the dialogue as `550 5.7.1 Relaying denied`.
