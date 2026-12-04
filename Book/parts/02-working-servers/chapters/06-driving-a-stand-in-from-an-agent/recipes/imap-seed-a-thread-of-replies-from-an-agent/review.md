<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-seed-a-thread-of-replies-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `seed-thread.cs`, and a fresh `verify.py` run on 2026-12-03 on windows with the pins in `.rel/p23` (surl and surl-mcp 0.1.16, curl and curl-mcp 0.4.0-preview.8, ModelContextProtocol.Core 2.4.0): 5 of 5 cases pass; `lint.py` reports 0 findings after the fixes.

## Findings

Fixed by the reviewer, all in `recipe.adoc`:

1. Rubric 11: the Problem did not name the protocol. It now says "stand-in Internet Message Access Protocol (IMAP) mailbox".
2. Rubrics 8 and 9: "both hosts" was undefined for a reader who opens only this recipe. The Solution now names `surl-mcp` and `curl-mcp` and spells out Model Context Protocol (MCP).
3. Rubric 9: URL is now spelled out on first use.
4. Rubric 6: `--mail-domain example.com` now says what it does here.
5. The Discussion listed the date as part of each envelope without saying that it is `NIL` here. It now says so and why (the `envelope` case shows the `NIL`; the program's messages have no `Date` header). "The first reply's ends" became "The first reply's envelope ends".
6. Rubric 5: "A mail client under test must group by the headers itself" is now limited to this server, which is what `no-thread-command` proved.

Left for the author:

7. The four seeded messages have no `Date` header, which RFC 5322 (cited here) requires. A mail client under test may order a thread by date. Adding dates to `seed-thread.cs` changes the expected output of the `envelope` case, which a reviewer may not change.
8. Rubric 7: the refusal of `THREAD` is a missing extension, not a locked-down default. A search of `surl --help all` (0.1.16) for "thread" found no option. The Discussion does not say that no option turns it on; no case covers that statement.
9. `seed-thread.cs` prints only threads that start at a message with no `In-Reply-To`. A reply whose parent is not in the mailbox, or an envelope line the pattern does not match, is left out without a message. The four seeded messages meet neither condition.

No case was added or changed.
