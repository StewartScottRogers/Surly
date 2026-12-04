<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-give-a-group-write-access-from-an-agent
Verdict: accept with fixes

Checked against Book/REVIEW.md; recipe.yml, recipe.adoc, who-may-write.cs and verified.yml; `verify.py` with surl-mcp 0.1.16, curl-mcp 0.4.0.0 and ModelContextProtocol.Core 2.4.0 on Windows, 2026-12-03 (7 of 7 cases pass after the fixes, `lint.py` 0 findings, page built with `build.py --only`); `surl` 0.1.16 on the console for the reply codes, a wrong password and an unknown account under `--allow-anonymous`, and that server without `readonly`; and `surl --help --allow-anonymous` and `--help --allow-plaintext-auth`. Linux and macOS were not run.

## Findings

1. Fixed, cases added: three claims in the Discussion had no case. I added `ftp-reply-codes` (reply 550 for Rita's write and Gus's two tries, 530 with no account), `without-uploads` (`rw` does not turn writes on) and `without-plaintext-auth` (every clear-text FTP login is refused, exit 67). The four earlier cases are unchanged.
2. Fixed, program changed for finding 1: `who-may-write.cs` gained the modes `codes`, `nouploads` and `noplain`, their header comment lines, and a wider read column in `codes` only. The output of the earlier modes is unchanged.
3. Fixed: the Discussion said the `anonymous` run's `readonly` "refuses every write whatever the grant says", which no case shows, since neither caller there reaches the share. It now says `readonly` is a precaution that plays no part in the table. On the console the table is the same without it.
4. Fixed: "To show a caller with no account finding the share missing, the anonymous case starts the server" now says what running the program with `anonymous` does, since the reader runs a program and has not been shown a case by that name.
5. Fixed: Uniform Resource Locator (URL) and JavaScript Object Notation (JSON) are spelled out on first use.
6. Not changed: the `anonymous` case claim says Ed's login is "accepted unchecked", and the case sends only Ed's correct password. On the console a wrong password and an unknown account also got exit 9 over FTP, and `surl --help --allow-anonymous` says FTP logs every USER and PASS in, so the Discussion's statement holds.
