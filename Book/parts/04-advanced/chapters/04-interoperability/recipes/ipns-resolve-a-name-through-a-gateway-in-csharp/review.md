<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ipns-resolve-a-name-through-a-gateway-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md and Book/AI.md: read recipe.yml, recipe.adoc, program.cs and verified.yml (status verified 2026-12-09, Surly.Surl.Api 0.1.18, Surly.Curl.Api 0.4.0-preview.15, both cases pass). I did not re-run verify.py; the verified file is current.

Findings:

1. Fixed (rubric 4, 5). The Discussion said the `UnsupportedProtocol` exception is thrown "before any request is sent". No case proves when it is thrown. Removed the clause; the code and message are proven by `solution`.
2. Fixed (rubric 4, 5). "`Surl.Api` does not check that a name is a valid one" was a claim with no case. Replaced with what the program shows: the gateway serves the paths its `Files` entries name, so `k51name` is a test label, not a resolved name.
3. Fixed (rubric 9). `API` was used without being spelled out. The Problem now spells out application programming interface on first use of `Surl.Api`.
4. Note, no change (rubric 4, 8). The Discussion's first sentence says console `curl` rewrites `ipns://` with `--ipfs-gateway`. This is a cross-reference pointer to the console recipe, not a case here. It is acceptable as a pointer; the recipe reads alone without it.
5. Note, no change (rubric 1, 3, 11). The Solution does what the Problem asks, in the simplest way (build the gateway address by hand, two gateways for two editions). The title and first sentence would be found by a search for fetching an `ipns://` name in C#. Both cases are specific enough for a port: exact refusal text, statuses and bodies for `solution`, and the 404-not-exception behaviour for `unknown-name`.
6. Voice (rubric 10): no exclamation marks, "simply" or "just". No cases added or changed.
