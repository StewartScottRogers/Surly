<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: jsonrpc-call-a-method-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14), Book/AI.md, recipe.yml, recipe.adoc, call-the-service.cs, mcp.json and verified.yml (status verified, all seven cases pass, Windows only, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0, 2026-12-11), with `surl --help` from the newest pin and `lint.py`. verify.py was not re-run: the prose fixes below touch no case.

1. Fixed (item 9). The Problem used "JSON-RPC" before spelling it out; the expansion came only in the Discussion. The Problem now reads "a JSON-RPC 2.0 (JavaScript Object Notation remote procedure call) service". The Discussion's own expansion of JSON is left as it is.
2. Fixed (item 7). The `surl-has-no-jsonrpc` paragraph said `surl` wants a login for a write but not why that is the default or which option loosens it. Added a paragraph of its own (item 14): writes are off by default because accepting them is a decision for whoever starts the server, and `--allow-uploads` in `start_server`'s `arguments` would take the body as an upload into served files, not answer it as a call (<<surl-readme>>; the wording follows `surl --help`, "Accept uploads into served files"). This sentence has no case; it is a citation, as item 5 allows. No case was added and none was changed.
3. Noted, no change (items 4, 5). The `bad-params` claim and the Discussion say `curl` refuses "before it sends anything". The case points at `/echo` and shows exit 2 with an empty `standardOutput`, which is consistent with nothing sent but does not prove it from the server side. A future case could ask the stand-in what it received; the claim is fair as written.
4. Noted, no change (item 8). The See Also and lint point at `jsonrpc-call-a-method-in-csharp`, which is parked (task 0439), not written. The site shows it as to come; it is a pointer, not a prerequisite.
5. Noted, no change. verified.yml covers Windows only, as recipe.yml's header says. Linux and macOS runs are still owed before release.

Items 1 to 3, 6, 10 to 14 pass: the solution answers the Problem with the fewest options; each option (`--jsonrpc`, `-s`, `-S`, `-f`, `-o`) is explained as used here; every other Discussion claim maps to a case or to <<jsonrpc2>>, <<curl-adr-1028>> or <<curl-readme>>; the voice is dry with no banned words; case ids and claims are specific enough to port; the Discussion names `-d` for agent-chosen ids and the console recipe for trying a call by hand; every paragraph is under 60 words.
