<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sse-read-a-server-sent-events-stream

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, with surl 0.1.18 and curl 8.23.0 from `.rel/p33` on Windows. `lint.py` passes for this recipe apart from the two warnings in finding 5. `verify.py sse-read-a-server-sent-events-stream` reports `verified`: all 12 cases pass, the added one included.

1. Fixed (item 4, a case added). The Discussion said `surl` has "no such subject in its help", and no case checked it. I added the case `surl-lists-no-sse`: `surl -V` exits 0, and its output names no `sse` among its protocols or extended protocols. It checks with `stdout-matches` and a negative lookahead, because the schema has no "does not contain" check. I added `-V` to `surl-options` and changed the sentence to match the case: "`-V`, which lists its protocols, names no `sse`". The cases that were there are unchanged.
2. Fixed (item 5). "Each request `--sse` makes asks for `Accept: text/event-stream`..." claimed more than the test shows. `request-fields` checks only the first request, because `/headers` is not repeated. Now reads "The first request `--sse` makes asks for...".
3. Fixed (item 13). The closing paragraph named WebSocket for two-way messages without a link. It now points to <<wss-send-and-receive-messages-over-tls>>.
4. No change (item 14). Every Discussion paragraph is under 60 words. The longest are the `--no-sse` paragraph and the `surl` paragraph, at 56 to 58.
5. For the author, no change. See Also and the planned triplet point to `sse-read-a-server-sent-events-stream-in-csharp` and `-from-an-agent`, which do not exist yet (`editorial/plan.yml`). Lint warns about both. The links will work once those recipes land. Until then, the published page has two dead links.
6. Note, no change. Verification ran on Windows only, as the specification's header comment says. Linux and macOS are the verifier's job.

Items 1 to 3 and 6 to 12 hold as written. The Problem is the reader's and can be searched. `--sse` is the whole Solution, and `-s` is explained. Every other option belongs to a case that tests it. The `surl` refusal (no event server) and the reason for the stand-in are explained. Acronyms (HTTP, URL) are spelled out. The voice is dry, with no banned words. The case ids and claims are specific enough to port from.
