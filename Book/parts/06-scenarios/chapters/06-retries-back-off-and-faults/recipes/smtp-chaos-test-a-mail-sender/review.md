<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-chaos-test-a-mail-sender

Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, chaos.cs and verified.yml; `verify.py` re-run on 2026-12-05 on the .rel/p23 pins (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, ModelContextProtocol.Core 2.4.0): 4 of 4 cases pass on windows; `lint.py` reports 0 findings. A scratch copy of chaos.cs, since deleted, printed curl's answers, the events and the exchanges.

## Findings

1. Fixed: SMTP, MCP, URL and JSON were not spelled out in the recipe, and `server_id` was not glossed.
2. Fixed: the prose said "both hosts" without naming `surl-mcp` and `curl-mcp`.
3. Fixed: the Problem says "your sender", but the program sends with the `curl` tool and nothing said how to put your own sender in its place. Two sentences added. No case runs a sender other than `curl`.
4. Fixed: the sentence that adds the lost-reply rule was hard to follow. It now says what is passed to `add_fault` and where the cut falls.
5. Confirmed by the scratch run, not by a case: order 1's first try was held 2 seconds at `MAIL` and refused `451` at `RCPT`, its second was dropped at `DATA`, its third delivered. The `faults` case checks only the order of the three events, not which try met each, and no case measures the 2-second hold. A case that prints each event's `exchange_id` would close this; it needs a change to chaos.cs, so none was added.
6. Confirmed by the scratch run, not claimed in the prose: `--retry 3` without `--retry-all-errors` does not retry the `451` (exit `55`, no retries). The option is needed. In the lost-reply run `curl` reported error `56` on the try that lost its confirmation.

No case was added or changed.
