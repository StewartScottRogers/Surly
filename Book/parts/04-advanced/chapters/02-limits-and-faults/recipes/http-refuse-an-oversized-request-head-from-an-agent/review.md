<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-refuse-an-oversized-request-head-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md and the pinned releases in `.rel/p23` (surl-mcp 0.1.16, Surl release v0.1.16; curl-mcp from Curl release v0.4.0-preview.8; ModelContextProtocol.Core 2.4.0) on windows, 2026-12-04: after the changes below, lint reports 0 findings and `verify.py` passes all 4 cases. Linux and macOS were not run.

## Findings

1. Fixed. The Discussion called the body of the `431` "`surl`'s own short text", but no case here reads the text, only its length. It now says the body is 36 bytes long.
2. Fixed. The Discussion did not say why the head is refused or how to accept it. Added: the option lowered the limit; give a larger size in `arguments`, or leave the option out.
3. Fixed. No source was named for `431`. Cited `rfc6585` in the Discussion and See Also, spelled out Request for Comments (RFC), and added it to `references:` in `recipe.yml`.
4. Fixed. Spelled out kibibyte (KiB) and Uniform Resource Locator (URL).
5. Fixed. "One `Cookie` of 1,200 bytes" was inexact: the header value is `session=` and 1,200 `x`. Reworded in the Solution and Discussion.
6. Fixed. `mcp.json` was called "the same configuration" as the program's, but it starts the hosts with `dnx` and the program starts them from `PATH`. Reworded.
7. Fixed. `server_id` is not taken by every other `surl-mcp` tool as written; the text now names `get_exchanges`. "A JSON element" is now "a JSON object".
8. Fixed in `refuse-big-heads.cs`. The bounded wait in the `recorded` scenario called `.Last()` on the exchange list, which would throw, not retry, if the list were still empty. It now retries. The header comment said the big cookie was "under the 1 KiB limit"; it is over it. No case was added or changed.
9. Left as is. The text of the `431` body is proved by the console recipe's `body-repeats-the-status` case, not here. The 1 KiB boundary is not tested to the byte; the cases keep a margin (600 and 1,200).
