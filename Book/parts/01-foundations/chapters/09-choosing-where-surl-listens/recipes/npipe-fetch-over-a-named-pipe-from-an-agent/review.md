<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-fetch-over-a-named-pipe-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, through-a-pipe.cs and verified.yml (verified, all 7 cases pass on Windows, 2026-12-11). I did not re-run verify.py. lint.py reports nothing for this recipe after my edits.

1. Fitness (1 to 3): fine. The Problem is the reader's; the Solution is the one `curl` call with `--npipe` plus `CURL_MCP_SOCKETS`. The relay is explained as a stand-in for a service, which `surl-mcp` cannot be. No change.
2. Truth (4, 5): the Discussion made claims with no case. Fixed by removal or rewording, all in recipe.adoc:
   - "`SURL_MCP_ROOT` and `CURL_MCP_ROOT` confine both to the folder the program runs in": removed; no case proves it.
   - "The URL's host and port are never looked up or connected to": reworded to say only that the host (`localhost` here) goes into the request.
   - "The same check applies to `--unix-socket`": removed; no case.
   - "separated by `;` on Windows" and the root-cannot-confine-a-pipe rationale: removed; no case uses two entries.
   - "Every case runs on Windows only" stays; the cases say so.
3. Rule 7 (why the refusal is the default): the paragraph now says the operator, not the agent, names the pipes, and that `CURL_MCP_SOCKETS` is the option that loosens it. The reason is a design statement, not a case; the author may want a citation if one exists.
4. Reader (9): acronyms HTTP and JSON were not spelled out on first use; both are now.
5. Item 13: the Discussion did not say when to use something else. Added a sentence naming the console recipe (no agent) and the Unix socket recipe (a socket file, not a pipe), both already linked in See Also.
6. Item 14: two paragraphs ran past 60 words. Split into one idea each (the `--npipe` options and the pipe name; the refusal, the wildcard; the relay and the real service).
7. Left for the author: the `unlisted-pipe` and `other-pipe` cases and the `not-a-pipe-path` case share one `stdout-matches` pattern, so a port could not tell them apart from claims alone (item 12). I did not change cases. The claims do differ in wording; consider distinct patterns.
8. Left for the author: no case shows a listed pipe with two entries, so the list separator is undocumented. Add a case if the Discussion should say it.
