<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-forward-mail-with-an-alias
Verdict: accept with fixes
Checked against the pinned builds in `.rel/p23` (surl 0.1.16; curl, which reports 8.22.0) on windows, 2026-12-04: `verify.py` verified, 11 of 11 cases passing in `verified.yml`; `lint.py` 0 findings after the fixes; the IMAP search, the `550` reply and three start refusals probed by hand; `surl --manual` on `--mail-alias`. `build.py` was not run.

## Findings

### Minor, fixed in `recipe.adoc`

1. The Solution was two sentences; `AI.md` asks for one before the generated block. Joined.
2. "UIDs `1` and `2`": the searches in `one-copy-per-mailbox` return message sequence numbers, not unique identifiers. Now "numbered `1` and `2`".
3. "Three mistakes in the alias itself stop `surl`" read as the whole list. The manual names others, such as an alias given twice or outside every `--mail-domain` (both exit `2` by hand). Now "Each of three mistakes in an alias".
4. "The running server accepts mail to such an address with exit `0`": the exit code is `curl`'s. Reworded.
5. "`--retry-all-errors` makes every failure count, which an unfinished delivery is" was hard to parse. Reworded.

### Noted, not changed

6. The `solution` claim says "each as UID 1", but its search prints sequence numbers. The claim holds: by hand, Ann's INBOX reported `UIDNEXT 2` with one message and `UID SEARCH ALL` printed `1`; `to-field-kept` and the seed fetch `UID=1` for Ann and Bob. A reviewer may not change the case.
7. Rubric item 7: for an alias that is also a mailbox, the Discussion says what the two options do and that `surl` will not take both, which is thin as a reason. The author's log says no source gives more. I saw none in the `--mail-alias` paragraph of `surl --manual`.
8. No case was added.
