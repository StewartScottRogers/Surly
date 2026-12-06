<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-test-a-shared-team-folder

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the pinned programs in `.rel/p26` (surl 0.1.16; Curl release v0.4.0-preview.11, reporting curl 8.23.0) with `verify.py` on windows (11 of 11 cases passed before the changes, 13 of 13 after), `lint.py` (exit 0), verbose wire traces of the same server, and the Surl README and glossary in `.rel/p25/src/Surl` (same Surl commit, d865bc0e1). `build.py` was not run. `Book/build/packages.yml` still pins Curl at 0.4.0-preview.8, which this run did not test.

## Findings

1. Fixed. The Discussion said `--crlf` is allowed on the SMTP upload "because SMTP sends no size first". That is false: the trace shows `MAIL FROM:<app@example.com> SIZE=122`. The sentence now says SMTP marks the end of a message with a line holding a lone dot, not by a byte count given in advance.
2. Fixed, with an added case, `uid-search`. The claims of `solution` and `file-from-inbox` say "UID 1" and "UID 3", but `?FLAGGED` and `?ALL` send `SEARCH`, which prints message sequence numbers. After an expunge in a probe, `SEARCH ALL` answered `1` while `UID SEARCH ALL` answered `2`. The claims are true here because nothing is removed from `Shared/team`; the new case shows the UIDs are 1, 2 and 3, and a new Discussion paragraph explains the difference and spells out unique identifier (UID). The existing claims are unchanged. The author may prefer to reword them to "message 1" and "message 3".
3. Fixed, with an added case, `non-member-read-reply`. "Answered as a folder that does not exist" and the claim of `non-member-read` were checked only by exit 67 and curl's `Select failed`. The new case asserts `NO [NONEXISTENT] Mailbox does not exist`.
4. Fixed (rubric 7). The refusal to Carol now says the reply does not tell her the folder is there, and that naming her in `--shared-folder` lets her in. The loosening is a reading of the option; no case starts a second server to show it.
5. Fixed. "In that case the app logs in" could be read as a condition; it now reads "In the test of this".
6. Fixed. RFC 5321 was cited for what `surl` does with mail; the citation now sits on the protocol's name.
7. Fixed (rubric 9). Uniform Resource Locator (URL) is spelled out on first use in the Discussion.
8. Fixed. The sentence on `-v` now says it is where the server's refusals are read, to cover the added case.

## Cases added by this review

`uid-search` and `non-member-read-reply`, both at the end of `recipe.yml` and marked "Added by review". Neither changes the mail store. No existing case was changed.
