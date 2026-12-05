<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-catch-a-duplicate-from-a-lost-reply-from-an-agent
Verdict: accept with fixes

Checked against the pinned releases in `.rel/p23` (surl-mcp and surl 0.1.16, curl-mcp and curl from Curl v0.4.0-preview.8) on windows, 2026-12-05: `lint.py` 0 findings, `verify.py` verified in four runs (4 of 4 cases in `verified.yml`); also `recipe.yml`, `recipe.adoc`, `lost-reply.cs`, the full `get_exchanges` answer of a hand run of a temporary copy of the program (`tries`), and `surl --aihelp` on faults and mail. `build.py` was not run, so the rendered page does not yet show the new prose.

## Findings

All were minor and are fixed in `recipe.adoc`. No case was changed or added.

1. Readability (rubric 8 and 9): "both hosts" and "agent" had nothing to stand on for a reader opening here, and Model Context Protocol (MCP) was never named. The Solution now says the program is a C# client playing the agent and that `surl-mcp` and `curl-mcp` are MCP servers.
2. Acronyms (rubric 9): spelled out MCP, URL and JSON, and CRAM-MD5 where added.
3. Options (rubric 6): `--mail-domain` and `--mailbox` were named without saying what they do here. Added.
4. Options (rubric 6): the SMTP URL's path, `/shop.example.com`, was unexplained. Added that it is the name given in `EHLO` (seen in the exchange record).
5. Options (rubric 6): the search's `-u` (Ann's login) was not mentioned. Added.
6. Refusals (rubric 7): the byte count depends on a CRAM-MD5 login and the recipe did not say why. Added that `surl` does not offer `PLAIN` or `LOGIN` over unencrypted `smtp://` by default, why, and that `--allow-plaintext-auth` would offer them and change the dialogue. The exchange record shows `250 AUTH CRAM-MD5` as the only mechanism; the option's effect rests on the cited documentation, not on a case.
7. Truth (rubric 5): "Only a reply lost after the message makes the duplicate" claimed more than two cut positions show. Now "Of the two cuts, only the one after the message makes the duplicate."

## Note, no change made

- Verified on windows only.
