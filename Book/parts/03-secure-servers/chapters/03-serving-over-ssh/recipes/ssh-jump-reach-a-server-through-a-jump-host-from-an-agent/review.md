<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, through-a-jump-host.cs and verified.yml (status verified, all six cases pass, Windows only; I did not re-run verify.py).

1. Fixed (item 14): the `start_server` paragraph ran to about 65 words and two ideas (the call, then the two servers' arguments). Split it in two.
2. Fixed (item 4): removed "No `HOME` of its own is needed, and your own `~/.ssh/known_hosts` is left alone." No case proves it. The `unknown-key` and `solution` cases already prove that the file `--knownhosts` names is the one read.
3. Left for the author (items 1 and 2): the title says "Reaching a Server", but no case reaches it; the pinned `surl` refuses every forward (surl ADR-0051). The Discussion says so plainly, but the Problem does not. A reader who searches for a working jump will find a refusal. Suggest one clause in the Problem or title ("and Finding Out Why It Is Refused"). Changing the title would need a rename decision (ADR-0019), so I did not.
4. Left for the author (item 4): "`SURL_MCP_ROOT` and `CURL_MCP_ROOT` confine both to the folder the program runs in" and "`wait_for_event` waits, up to five seconds" describe the program, not a case. They are restatements of the code, so I let them stand; a stricter reading would cut the first.
5. Left for the author (item 4): "the fix is on the jump host, not in the agent" is an inference from exit 7 plus the accepted login, not a case claim. It is sound given `bastion-accepted-the-login`, but could say "the refusal comes from the jump host".
6. Minor (Solution shape, AI.md step 4): the Solution is three sentences before the generated block; the template asks for one. Not changed.
7. Passed: items 3 (no option only to pass the test), 5, 6, 7 (refusal explained, no loosening option exists in the pinned `surl`, said so and cited), 8, 9, 10, 11, 12 (case ids and regexes are specific enough to port) and 13 (HTTP proxy case named and linked; console twin linked).

No cases were changed or added.
