<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-fail-one-command
Verdict: accept with fixes
Checked against the pinned releases in `.rel/p23` (surl 0.1.16, release v0.1.16; curl 8.22.0, release v0.4.0-preview.8) on windows, 2026-12-04: lint 0 findings; verify 10 of 10 cases before the fixes and 11 of 11 after; `build.py` run; a scratch server for the absent-message and `SELECT` exchanges.
## Findings
1. Fixed. The Discussion said a missing message gives the same exit `78`, with no case. Added the missing case `absent-message` (UID 99 as Fay, who has no rule: `A004 OK FETCH completed`, exit 78). No existing case changed.
2. Fixed. It also said a client has "only the response code in the text" to tell a refused fetch from an absent message. On the wire the absent one is answered `OK` and the refused one `NO`. Rewritten to say that.
3. Fixed. The Solution did not show the client's error, which the Problem asks for, and the generated block says `curl` "prints nothing". Added a sentence giving the standard error line.
4. Fixed. "In a real test" pointed the app at port `8143`; the book's IMAP listener is on `8081`.
5. Fixed. "The second `seed` line" named a `recipe.yml` key the reader never sees. Now "the second `curl` line".
6. Fixed. `UID` was not spelled out, and `;UID=1`, `;SECTION=TEXT` and `?ALL` were not explained.
7. Fixed. Three claims went past the cases: "everything else was never touched" (only a `SEARCH` is tested); "before any fetch or search is sent" for Dee (the case checks exit 67 and the message); "a mistyped rule cannot start a server that fails in some other way" (the case tests only a reply of the wrong shape; a scratch server started with a rule naming an account it did not have).
8. Left, because cases are not the reviewer's to change: the claim of `reply-shape` ends "so a mistyped rule cannot start a server", which is wider than its test (see 7). An author revision should narrow it to a mistyped reply.
9. Left, for a mechanic: `build.py` writes "`curl` prints nothing and exits N" for a solution whose expected output is only on standard error. "Prints nothing on standard output" would be true.
