<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-send-a-request-through-oblivious-http-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `through-the-relay.cs` and `verified.yml`. `verified.yml` (2026-12-11, Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0) records all seven cases passing, so I did not run `verify.py` again. `lint.py` reports nothing for this recipe. Every cited key is in the bibliography and both linked recipes exist. I added no case and changed no case.

1. Fixed (items 10 and 6). The `HEAD` paragraph said "its option would reach the relay's post as well as the sealed request", where "its option" had no clear referent. It now reads "`-I` would apply to the post to the relay as well as to the sealed request", with the same citation.
2. For the author, minor (item 5). The `no-head-request` claim and the Discussion say exit `2` comes "before anything is sent". The case checks the exit code and message but not `ohttp.log`, because the program prints the log only on success. Exit `2` is a command-line error, so the claim is very likely true, but the test does not show it. Printing the log lines after a failed call, and expecting none in this case, would prove it. That changes the case's expected output, so it is not mine to make. It does not hold up acceptance.
3. Note (item 7). The `HEAD` refusal gives its reason but does not say whether any option allows it. If none does, a sentence saying so, cited to `curl-adr-1157`, would close item 7. Not blocking.

Passes, no change:

- The Solution does what the Problem asks, and every option is there for the Problem or for a claim, not only to make the test pass (items 1 and 3).
- The Problem is in the reader's words and names the relay, the keys and MCP; the title and first sentence would be found by a search for the task (items 2 and 11).
- Every Discussion claim is a case or a restatement of one, or a protocol fact cited to `rfc9458`, `rfc9292`, `rfc9180` or `curl-adr-1157` (items 4 and 5). The `keys-from-a-file` claim now matches what its case checks.
- Every `curl` option (`--ohttp-relay`, `--ohttp-keys`, `-s`, `-S`, `-o`, `-w`, `-A`, `-H`, `-I`) and the `ohttp.py` `--host` option is said in what it does here (item 6).
- The relay's `404` is explained: this relay serves only `/relay` (item 7).
- The recipe reads alone; the console twin is a pointer, not a prerequisite (item 8).
- AI, HTTP, MCP, SDK, URL, HPKE and JSON are spelled out on first use (item 9).
- The voice is plain, with no exclamation marks, "simply" or "just" (item 10).
- The case ids and claims name the options, exit codes and log lines exactly enough to port (item 12).
- The last Discussion paragraph says when not to use the recipe and links `http-run-a-test-proxy-from-an-agent` and `masque-run-http3-through-a-masque-proxy-from-an-agent` (item 13).
- Every Discussion paragraph is one idea and at most 53 words (item 14).
- The cases have been run on Windows only. The Linux and macOS runs are still owed.
