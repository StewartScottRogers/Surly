<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ipfs-fetch-content-through-a-gateway

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, reading recipe.yml, recipe.adoc and verified.yml; all seven cases pass in verified.yml (surl 0.1.18, curl 8.23.0, Windows, 2026-12-09), so I did not re-run verify.

1. Fitness (1 to 3): the Problem is the reader's (a local gateway so tests never reach the public network), and the Solution is the minimal command, `--ipfs-gateway` against `surl --directory`. No option exists only to pass the test. Fine.
2. Fixed (item 5, unproved claim): removed "A test that must see a hash mismatch needs a different tool." No case shows it.
3. Fixed (item 5, "every"): "a reason to pass the option explicitly in every test" became "a reason to pass the option explicitly", and the prose now says the `no-gateway` case depends on the machine having no gateway configured for `curl` to find. That case would fail on a machine with an IPFS gateway configured, which `curl` finds by itself. Left the case as is; a future port should know it is environment-dependent.
4. Fixed (item 9): "URL" was used without being spelled out; the sentence now says "address" instead.
5. Not fixed, minor (item 4): "refuses the address before sending a request" in the no-gateway paragraph is not proved by the case, which shows only exit 37 and the message. The server was not running in a way that would record a request. Either accept it as a plain reading of the message, or add a case with a log assertion when the schema allows one.
6. Not fixed, needs the author (item 8): See Also points to `ipfs-fetch-content-through-a-gateway-in-csharp` and `...-from-an-agent`, which are planned in editorial/plan.yml but do not exist yet, so the cross-references dangle until those recipes land. The recipe reads alone without them.
7. Item 11 and 12: the Problem sentence and case ids (`address-curl-asked-for`, `path-after-the-identifier`, `missing-content-with-f`, and so on) are specific enough for a port to implement from. Voice (item 10) is plain, with no exclamation marks, "simply" or "just".

No cases were changed or added.
