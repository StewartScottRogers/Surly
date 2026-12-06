<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: https-trust-a-test-ca-end-to-end-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, reading recipe.yml, recipe.adoc, trust-ca.cs and verified.yml (status verified, 2026-12-06, windows only: surl-mcp 0.1.16, curl-mcp 0.4.0.0; 5 of 5 cases pass). I did not re-run verify.py.

1. Fixed (minor, prose only): spelled out Internet Protocol (IP) and JavaScript Object Notation (JSON) on first use (REVIEW 9).
2. Fixed (minor): "A server serves one certificate" was a general claim with no case; it now says each server here takes one `--cert` (REVIEW 5).
3. Left, for the author: the Discussion says the `transfer` tool has a `caFile` but nothing for revocation, which is why the agent uses `curl`. No case shows this; it is a statement about the tool's schema. Add a case that lists the tools, or cite the surl/curl-mcp documentation, or drop the sentence (REVIEW 4).
4. Left: "Delivery is asynchronous" and the ten-second wait are in the program but no case proves them; the solution case only shows the mail was there after the wait. Soften to "the agent waits for the `store_changed` event before counting" if a case is not added (REVIEW 4, 5).
5. Left: the cause given for the Windows exit 60 (the TLS library asks about revocation and the certificates name no list) is stated as fact; the case proves only the exit code. Say "because" less firmly, or cite (REVIEW 5).
6. Left: `--ssl-no-revoke` is on every call on every platform, but only Windows is verified and no case shows it is harmless elsewhere. Run verify on Linux and macOS before publishing (REVIEW 5).
7. Fitness: Problem is in the reader's words and matches the Solution; no option is there only to pass the test. The See Also targets exist. Case ids and claims are specific enough for a port (REVIEW 1, 2, 3, 11, 12). The voice is right; no exclamation marks, "simply" or "just".
