<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-get-a-token-and-call-an-api-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml (status verified, all 10 cases pass, Windows only, 2026-12-12); I did not re-run verify.py.

1. Fitness (items 1 to 3): the Solution does what the Problem says, in the agent's own `curl` tool call, and the simplest route is used (`transfer` is shown to be unable to do it). No option is there only to pass a test. Nothing to change.
2. Truth (items 4 to 7): every Discussion claim has a case: `solution`, `what-is-sent`, `cached`, `cache-outside`, `wrong-secret`, `device`, `device-sign-in`, `console-sign-in`, `device-expired`, `transfer`. The `PathRefused` refusal says why (the host is confined to `CURL_MCP_ROOT`). Two small claims have no case of their own: that the cache is "a file" in the folder (it rests on curl-adr-1034), and that an empty value turns the cache off (the `console-sign-in` case uses `""` but asserts only the sign-in line). Neither is wrong; add a case if the author wants them proved here.
3. Minor fix made, no case changed: the device-flow paragraph said the agent "reads it there and passes it to its user", which the next paragraph contradicts (the line arrives only after polling ends, too late to act on). It now reads "the agent can read it there".
4. Reader (items 8 to 10): readable alone; acronyms are spelled out on first use; the voice is dry, with no exclamation marks, "simply" or "just".
5. Machine (items 11, 12): the Problem and case ids are specific enough for a port. The stand-in token server is part of the claim and is stated as such, so a port knows it is not testing a real authorization server.
6. When not to use (item 13): met. The Discussion names `transfer` (use `curl`), the device flow for an agent (use client credentials), and `--oauth2-bearer` for an existing token, with links.
7. Length (item 14): the paragraphs on the `curl` tool and on the stand-in server run near the 60-word limit; I left them. Splitting each at its second sentence would be tidy.
8. Coverage note: only Windows has been verified. The recipe's own header says so; it is not `published` on all three platforms until CI runs them.
