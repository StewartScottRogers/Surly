<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-despite-a-bad-recipient-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, send-minutes.cs, the console recipe smtp-send-despite-a-bad-recipient, and `verify.py` run on 2026-12-03 on windows with the pins in `.rel/p23` (surl-mcp 0.1.16, curl-mcp 0.4.0.0): verified, before and after the fixes; `lint.py` 0 findings. No case was added or changed.

## Findings

1. Fixed: Model Context Protocol (MCP), Uniform Resource Locator (URL) and JavaScript Object Notation (JSON) were not spelled out, and "both hosts" did not name `surl-mcp` and `curl-mcp`.
2. Fixed: the Solution was two sentences; it is now one.
3. Fixed: the Discussion did not name the option behind the refusal's default. It now says what `--mail-domain` sets and that it is for your own domains, as the console recipe does.
4. Fixed: `--crlf` was described as supplying line ends, but the fixture's lines already end in carriage return and line feed. The prose now says so. The option stays in the program because the cases are not the reviewer's to change; the author may drop it in a revision.
5. Fixed: claims with no case here were cut or narrowed: "before `DATA`" and "marked as a tool error" for the send without `--mail-rcpt-allowfails` (no case reads that exchange or the error flag; the console recipe has `no-data-without-allowfails`); "nothing in it names Carol" (standard output is not checked); "the copies say nothing" (only Ann's `To:` header is read); the example event `name` with `UID=1` (the program checks only the address prefix); "Dee, accepted before Carol was refused" (Dee's reply is not read here).
6. Fixed: `exit-codes` in recipe.yml listed only 0; the Discussion reports 55 and the program returns 1 when a delivery does not arrive. Now `[0, 1, 55]`.
7. Left: the `without-allowfails` case claim says Dee was "accepted first", which its output does not show. A future revision could add a case that reads that exchange for Dee's `250` and the absence of `DATA`.
8. Left: `sent-once` counts `store_changed` events only up to Cy's, the last accepted recipient, so it would not see a later extra delivery. The `{"timed_out":true}` answer is described from the tool, as the program handles it; no case provokes it.
