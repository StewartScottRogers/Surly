<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-page-through-a-large-mailbox-in-process
Verdict: accept with fixes

Checked against Book/REVIEW.md and Book/AI.md, reading recipe.yml, recipe.adoc, page-mailbox.cs and verified.yml, and running `verify.py` with the programs from `.rel/p23` (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100, on 2026-12-03): the 5 original cases passed before any change, and all 7 pass after the fixes, on Windows only. `lint.py` reports 0 findings and `build.py --only` renders the recipe.

## Findings

All are fixed; none is left for the author. No existing case was changed.

1. Fixed (program): the walk read `page.Messages[0]` and `page.Messages[^1]` without checking that the page held anything, and read `seen[^1]` at the end the same way. A reader who copied it and met an empty mailbox would get an exception instead of a result. The loop now stops on an empty page before reading it, and the last message is read back only if one was seen. The header comment lists the two new modes.
2. Added a missing case, `empty-mailbox`: a mailbox with no messages ends the walk with 0 messages seen. The Discussion now says so, and "the walk never asks for an empty page" now reads "never asks for an empty page after a full one".
3. Added a missing case, `limit-zero`: the `limit` claim says "outside 1 to 1000", but only 1001 was tried. A limit of 0 is refused with the same exception and message. The Discussion now names both. (The upper accepted bound, 1000, is already used by `deleted-mid-walk`.)
4. Fixed (rubric 2 and 11): the Problem did not name the protocol. It now says Internet Message Access Protocol (IMAP) stand-in server.
5. Fixed (rubric 9): URL was not spelled out. It is now, at its first use in the Discussion, where IMAP is no longer expanded a second time.
6. Fixed (rubric 5): "A UID names one message for good" was broader than RFC 9051, which ties that to the mailbox's UID validity value. The sentence now says so.
