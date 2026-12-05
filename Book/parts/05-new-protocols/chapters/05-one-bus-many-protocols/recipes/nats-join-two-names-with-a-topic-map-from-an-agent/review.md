<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: nats-join-two-names-with-a-topic-map-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, map-topics.cs, verified.yml and a verify.py run on windows, 2026-12-05, with the .rel/p23 pins (Surl v0.1.16, Curl v0.4.0-preview.8): 6 of 6 cases pass after the fixes, lint.py reports 0 findings, build.py completes.

## Findings
All fixed by the reviewer.

1. Rubric 4: "NATS keeps nothing for a late one" had no case. Added a case, `late-subscriber-missed`, with a `late` mode in map-topics.cs: the MQTT publish is kept on shop/orders/new, and a NATS subscriber started afterwards ends with curl exit 28 and no payload. The five earlier cases are unchanged. The Discussion now says what that case shows.
2. Rubric 1: the Solution command shows one direction of a Problem that asks for both. The Discussion now gives the command for the other, `dotnet run map-topics.cs -- back`.
3. Rubric 9: "URL" and Model Context Protocol (MCP) were not spelled out in the prose. Both now are, and `start_server` is named as a `surl-mcp` tool.
4. Rubric 7: the login refusal named no reason. Added why it is the default, and named `--allow-anonymous` as the option that loosens it.
5. Rubric 6: the program's own exit codes (0, 1, 2), which recipe.yml lists, were not explained. Added one sentence.
