<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14: `recipe.yml`, `recipe.adoc`, `through-a-jump-host.cs` and `verified.yml` (all six cases pass on Windows, 2026-12-11, `curl-mcp` 0.4.0.0, `surl-mcp` 0.1.18, ModelContextProtocol.Core 2.4.0). `lint.py` reports nothing for this recipe after the fixes. No case was changed and none was added.

1. Fixed, item 14: the paragraph on the known-hosts file ran to 74 words and held two ideas, the line the program writes and where the line goes on a reader's own machine. Split at "On your own machine".
2. Fixed, item 7: the Discussion said why `surl` refuses the `direct-tcpip` channel but not which option would loosen it. Added "the pinned `surl` has no option that allows it", which restates surl ADR-0051's "refuses every `direct-tcpip` channel" and matches `surl --help` at the pin, where no forwarding, channel or jump option appears. When a later `surl` gains one, this sentence and the solution case both change.
3. Note, item 1: the Solution cannot show a fetch that succeeds, because the pinned `surl` will not forward. The recipe says so plainly and makes the solution the agent telling the three failures apart, each one shown from both sides. That is the honest solution at this pin; no finding.
4. Note, items 4 and 5: every claim in the Discussion is a case or a cited restatement. The `-k` and `--knownhosts` sentence is a pointer to the console twin, where those cases live, not a claim made here.
5. Note, items 9, 10 and 13: AI, SSH, MCP, SDK, SFTP, HTTP and RFC are spelled out on first use; no exclamation marks, "simply" or "just"; the HTTP proxy alternative is named and linked to `http-run-a-test-proxy`, which exists.
