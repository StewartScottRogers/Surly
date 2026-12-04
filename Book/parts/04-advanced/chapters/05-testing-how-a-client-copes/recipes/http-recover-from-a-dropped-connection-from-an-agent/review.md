<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-recover-from-a-dropped-connection-from-an-agent

Verdict: accept with fixes

Checked on 2026-12-04 against `Book/REVIEW.md`, with the pinned surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, dotnet 11.0.100 and ModelContextProtocol.Core 2.4.0 (`.rel/p23`) on Windows: the three earlier cases passed before any change, all 4 cases pass after the fixes, lint 0 findings, build succeeds. Also read `surl --aihelp testing` for `--fault`. Linux and macOS were not run in this review.

## Findings

1. Fixed, case added: nothing showed that `path=/hello.txt` limits the rule, or that `exchange_count` counts connections rather than requests. Added `other-path`: two requests for `/other.txt` on one connection both get `404`, `exchange_count` is 1, no `fault_applied`, `f1` keeps `remaining` 1. This adds an `other-path` branch and its header comment line to `recover.cs`, and two sentences to the Discussion. The three earlier cases are unchanged.
2. Fixed: `-s` and `--retry 1`, `--retry-all-errors` are now each explained by what they do here.
3. Fixed: the Discussion now says why the rule has `stage=command` (a rule that names a path needs it) and points to the console recipe, whose `path-needs-command-stage` case shows the refusal. No case here shows it.
4. Fixed: `mcp.json` was called "the same configuration" as the program's; it starts the hosts through `dnx` at pinned versions, and now says so.
5. Fixed: "every other `surl-mcp` tool takes" `server_id` was wrong, since `list_servers` is called without it. Now "the later calls about this server take".
6. Fixed: "the rule was added after the server started, so nothing else had a chance to spend it" claimed more than was shown. Now says the rule is added after `start_server` has answered and the program sends nothing before its own fetch.
7. Fixed: removed "in-process" from the description of the `curl` tool in the Discussion; no case shows it.
8. Fixed: the bounded wait on `get_events` before reading the record was not in the Discussion; added.
9. Fixed: URL spelled out on first use; "ID" replaced with "identifier".
10. Left as is: what `--retry-all-errors` covers beyond a dropped connection, and what `curl` counts as transient, rest on the cited curl manual.
