<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-send-a-request-through-oblivious-http-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `through-the-relay.cs` and `verified.yml`. `verified.yml` (2026-12-11, Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0) records all eight cases passing, so I did not run `verify.py` again. `lint.py` reports nothing for this recipe. Every cited key is in the bibliography. I added no case and changed no case.

1. Fixed (items 4 and 5). The Discussion said a `-d` without `-X PUT` "would be a `POST`, answered `405`". No case shows it, so it was a guess; I removed the sentence. If the author wants it back, it needs a case.
2. Fixed (items 5 and 14). The body paragraph ran to about 85 words and said the body "is never in the relay's post as anything but sealed bytes". The test does not show that: the relay logs headers, not the body. I split it into three short paragraphs and moved the sealed-body statement to a plain restatement of the protocol, cited to `rfc9458`.
3. For the author, minor (item 5). The `no-head-request` claim and the Discussion say exit `2` comes "before anything is sent". The case checks the exit code and message, not `ohttp.log`, because the program prints the log only on success. Printing the log after a failed call and expecting no lines would prove it. That changes the case's expected output, so it is not mine to make.
4. For the author, minor (item 5). The Discussion says a relay that answers "anything but `200`" is exit `22`. The case proves only `404`. "A relay that answers `404`" would match the test, or a second case could cover another status.
5. Note (item 7). The `HEAD` refusal gives its reason but does not say whether any option allows it. If none does, one sentence saying so, cited to `curl-adr-1157`, would close it. Not blocking.

Passes, no change:

- The Solution does what the Problem asks. Every option is there for the Problem or for a claim, not to make the test pass (items 1 and 3).
- The Problem is in the reader's words and names the relay, the keys and MCP, so a search for the task would find it. The one sentence is enough for an index decision (items 2 and 11).
- Every other Discussion claim is a case, a restatement of one, or a protocol fact cited to `rfc9458`, `rfc9292`, `rfc9180` or `curl-adr-1157` (items 4 and 5).
- Each `curl` option (`--ohttp-relay`, `--ohttp-keys`, `-s`, `-S`, `-o`, `-w`, `-A`, `-H`, `-I`, `-X`, `-d`) and the fixture's `--host` is said in what it does here (item 6).
- The relay's `404` is explained: this relay serves only `/relay`. Exit `8` for non-key bytes is stated and cited (item 7).
- The recipe reads alone; the console twin is a pointer, not a prerequisite (item 8).
- AI, HTTP, MCP, SDK, URL, HPKE and JSON are spelled out on first use. QUIC is used as a name in the closing paragraph and is not expanded; it is a proper name rather than an abbreviation, so I left it (item 9).
- The voice is plain and dry, with no exclamation marks, "simply" or "just" (item 10).
- The case ids and claims name the exit codes, messages and log lines, enough for a port to implement without the prose (item 12).
- The last Discussion paragraph says when not to use it and links the proxy and MASQUE recipes (item 13).
