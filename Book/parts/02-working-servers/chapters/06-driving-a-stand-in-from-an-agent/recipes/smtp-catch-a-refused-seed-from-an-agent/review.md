<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-catch-a-refused-seed-from-an-agent

Verdict: accept with fixes

Checked against REVIEW.md, recipe.yml, recipe.adoc, seed-or-correct.cs, verified.yml, the Surl v0.1.16 source pinned in .rel/p23 (README, ADR-0050, ADR-0053, surl-mcp README), and a fresh `verify.py` run on 2026-12-03 on windows (surl-mcp 0.1.16, curl-mcp 0.4.0.0): verified, and verified.yml came out unchanged.

## Findings

All fixed by the reviewer in recipe.adoc. No case was added or changed.

1. Truth. The accept-and-discard behaviour was cited to RFC 5321, which provides `550` for an unknown recipient. Fixed: RFC 5321 is now cited for `550`, and the Surl README for the discard and its reason.
2. Truth. The Discussion said `list_mailboxes` for the unknown address "is a tool error". The `smtp` case prints only the text, not the error flag. Fixed: it now says the tool "answers" that text.
3. Fitness. The Problem speaks of a typo, but the program's correction only handles letters added to the end of a mailbox name. Fixed: the Discussion now says so.
4. Refusals. `NoSuchAccount` named no setting that would change it. Fixed: added the `--mailbox` fix, and a See Also pointer to the catch-all recipe for mail sent over SMTP.
5. Reader. "Both hosts" was never defined, so the recipe could not be read alone and the Problem did not say it was about MCP. Fixed: MCP is spelled out in the Problem, `surl-mcp` and `curl-mcp` are named in the Solution, and URL is spelled out.
6. Reader. The `shop.example.com` path on the SMTP URL was unexplained. Fixed: one sentence.
