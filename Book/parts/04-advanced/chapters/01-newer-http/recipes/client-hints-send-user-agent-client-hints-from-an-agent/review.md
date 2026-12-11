<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: client-hints-send-user-agent-client-hints-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), reading `recipe.yml`, `recipe.adoc`, `send-hints.cs`, `mcp.json` and `verified.yml` (all eight cases pass on Windows, surl-mcp 0.1.18, curl-mcp 0.4.0, 2026-12-11; not re-run, since no case or program changed). `lint.py` exits 0 after the fixes. Its only note here is the pointer to `client-hints-send-user-agent-client-hints-in-csharp`, a twin still to come, which the site shows as planned.

1. Fitness (1 to 3): The Solution does what the Problem asks. The `solution` case shows `--client-hints` sending all three hints and `get_exchanges` showing exactly what arrived. The `by-hand` case covers a reader who needs a browser's hints rather than curl's own. Each option is there for the reader, not for the test: `--http1.1` and `--cacert` serve only the https case, and the Discussion says why. No change.

2. Truth (4), fixed: The Discussion said "`transfer` sends no `User-Agent` unless its `userAgent` field names one". The first half is the `browser-hints-by-hand` case, but no case in this recipe covers the `userAgent` field. Reworded to what the case shows ("`transfer` sent no `User-Agent` here"), and the field is now a pointer to `http-check-headers-reach-the-server-from-an-agent`, whose `user-agent-field` case proves it.

3. Truth (5), not changed: "`Sec-CH-UA-Platform` names the operating system `curl-mcp` runs on" (prose and the `solution` claim). The pattern only checks for a quoted, non-empty value, and verification has run on Windows alone. The case cannot check the value without a pattern per platform. Left as is, since the cases are not the reviewer's to change. Once Linux and macOS verify, the author may want the claim narrowed or the pattern made per platform.

4. Truth (5), not changed: "HTTP/2 would send its headers compressed" and "`-s` keeps the progress meter out of the answer" have no case. Both are general facts about the protocol and the option, given to explain why an option is used, not claims about this result. Acceptable as they stand.

5. Reader (9), fixed: "URL" was used without being spelled out. It is now "Uniform Resource Locator (URL)" on first use. AI, MCP, SDK, HTTP and HTTPS were already spelled out. Voice (10): no exclamation marks, no "simply" or "just".

6. When (13), fixed: The Discussion did not say when to use something else. A last sentence now points a reader with no agent to `client-hints-send-user-agent-client-hints`, the console recipe.

7. How long (14), fixed: Five Discussion paragraphs were over 60 words (71, 69, 75, 67, 73). Each was split at its second idea, with no words changed except the fixes in findings 2 and 6. The longest paragraph is now 57 words.

8. Refusals (7), no change: Surl refuses nothing here. Curl holds the hints back from a plain-http name; the Discussion says why (it sends them only where a browser would) and shows that the check is on the host name. No case shows an option that loosens it, and `-H` sending a hint to such a name has no case, so the Discussion rightly does not offer it.

9. Machine (11, 12), no change: The Problem's first sentence is enough to pick this recipe from the index. The case ids and claims, with anchored patterns that give the header order, are precise enough to port.

No case was added or changed.
