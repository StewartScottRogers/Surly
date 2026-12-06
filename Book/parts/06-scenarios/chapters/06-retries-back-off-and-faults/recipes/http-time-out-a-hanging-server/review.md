<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-time-out-a-hanging-server
Verdict: accept with fixes
Checked against REVIEW.md (items 1 to 12), with `verify.py http-time-out-a-hanging-server` run on the newest pins (surl 0.1.16, curl 8.23.0, windows): 6 of 6 cases pass. Cross-referenced recipes exist.
1. Fixed (minor, item 9): "ID" was not spelled out; now "identifier (ID)".
2. Fixed (minor, items 4 and 5): the Discussion said that without `-m` curl "waits as long as the server does" and that `28` tells a timeout from `56`. No case here proves either (the connect-timeout case shows only that `--connect-timeout` does not stop the wait). Removed the first sentence; reworded the second to a pointer to the dropped-connection recipe, with no claim of its own.
3. Fixed (minor, item 5): "connection and all" for `-m` is a manual claim, not tested here; added the `curl-manual` citation.
4. Fitness (1 to 3): Problem is the reader's; the Solution is one rule and one `-m`. `-v`, `--log-file` and `--retry` serve the extra cases, each used and explained in the Discussion. Overlap with `http-slow-down-one-path` is acknowledged in See Also and the recipe adds the connect-timeout, retry and server-count cases.
5. Margins: hold of 5 s against `-m 2` leaves 3 s; acceptable, and the Discussion says "five seconds or more" where timing is asserted.
6. Machine (11, 12): case ids and claims are specific; the `stdout-matches` regex and the stderr warning text are exact enough for a port.
7. Voice: no exclamation marks, "simply" or "just".
