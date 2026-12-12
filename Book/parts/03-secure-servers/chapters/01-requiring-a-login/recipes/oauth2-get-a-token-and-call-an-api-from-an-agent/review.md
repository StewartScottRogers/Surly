<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-get-a-token-and-call-an-api-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14) and `Book/AI.md`, with `recipe.yml` (10 cases), `recipe.adoc`, `call-the-api.cs` and `verified.yml` (status `broken`, 2026-12-11, Windows). `verify.py` was run again with the newest pins (`.rel/p34`): 9 of 10 cases pass, `device-sign-in` fails with the same output as in `verified.yml`.

1. **The one failing case is a program fault, and the prose says so (items 4 and 5).** `device-sign-in` expects the device flow's sign-in line in the `curl` tool's `standardError`. `curl-mcp` 0.4.0-preview.19 writes it to the host's own standard error, so the answer lacks it. The `console-sign-in` case shows the pinned console `curl` writes the line to standard error, so the case is right and the program is wrong. The Discussion states the failure and does not claim the line arrives. This is the verify gate, not a prose defect, so it does not send the recipe back. It cannot be `published` until a `curl-mcp` release passes the case. Once it does, change the paragraph that says `curl-mcp` 0.4.0-preview.19 "does not" and that the case "fails until `curl-mcp` does" to a plain statement.

2. **A claim rests on another recipe, not on a case here (item 4), minor.** "a loopback Internet Protocol (IP) address, which `oauth2-get-a-token-and-call-an-api` shows is the one exception `curl` makes" has no case in this recipe. The `solution` case does show plain `http` to a loopback token endpoint works, so the sentence is true as far as this recipe goes. The "one exception" is the cross-reference's claim, and it is a pointer, not a prerequisite. No change.

3. **See Also points at a recipe not written yet (item 8), minor.** `oauth2-get-a-token-and-call-an-api-in-csharp` is a planned title, which the build marks as to come. It is a pointer, not a prerequisite. No change.

4. **Paragraph length (item 14), minor.** A few Discussion paragraphs sit at about 60 words (the `start_server`, stand-in, cache and "tool answers only when `curl` ends" paragraphs). Each holds one idea. No change.

5. **Pointer to the earlier reviewer's wording (item 5), checked.** "so the agent never handles the token" is bounded by the Problem's "rather than the agent handling it", and the prose does not claim the token is out of the agent's reach. No change.

No fixes were made in this run, and no case was added or changed.

Items 1 to 3, 6, 7 and 9 to 13 pass:

- The Problem is in the reader's words and names both flows. The Solution is the plainest call the two programs allow.
- The token cache inside the folder is needed to carry a token from one call to the next, and the prose says why.
- Every option used is explained as used here: `--oauth2-client-credentials`, `--oauth2-device`, `--oauth2-device-url`, `--oauth2-client-id`, `--oauth2-client-secret`, `--oauth2-token-cache`, `--cacert`, `-s` and `-S`.
- The `PathRefused` refusal says why it happens and how to avoid it. The `67` and `28` exit codes are explained.
- Every acronym is spelled out on first use. The voice is plain, with no exclamation marks, "simply" or "just".
- The recipe says when not to use it and what to use instead: `transfer` has no field for a flow, `--oauth2-bearer` serves a token the agent already holds, and a program acting for itself uses client credentials, not the device flow.
- The case ids and claims are specific enough to port.
