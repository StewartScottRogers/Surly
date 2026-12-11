<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-get-a-token-and-call-an-api-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14) and `Book/AI.md`, with `recipe.yml` (10 cases), `recipe.adoc`, `call-the-api.cs` and `verified.yml` (status `broken`, 2026-12-11, Windows, `.rel/p33`: 9 of 10 cases pass, `device-sign-in` fails). `verify.py` was not run again; `verified.yml` is from today and the recipe's cases have not changed since.

1. **The one failing case is a program fault, and the prose says so (items 4 and 5).** `device-sign-in` expects the device flow's sign-in line in the `curl` tool's `standardError`; `curl-mcp` 0.4.0-preview.17 writes it to the host's own standard error instead. The new `console-sign-in` case shows the pinned console `curl` writes that line to standard error, so the case is right and the program is wrong. The Discussion states the failure plainly and does not claim the line arrives. The fault is in `Factory/Decisions-Inbox.md` (0502) for filing; nothing in `Factory/Faults.yml` names this recipe yet. To publish, the verifier still has to file it with `verify.py --program-tasks`, and a `curl-mcp` release has to pass the case. That is the verify gate and the verifier's work, not a defect in this recipe's prose, so it does not send the recipe back. Once the fault is fixed, change the sentence "`curl-mcp` 0.4.0-preview.17 does not, so the `device-sign-in` case ... fails until it does" back to a plain statement.

2. **Fixed: an overstatement (item 5).** "so the agent never holds the token" now reads "so the agent never handles the token". The token sits in the cache file inside the folder the agent shares with `curl-mcp`, so the agent could read it. No case proves it is out of the agent's reach, only that the agent never passes it. The new wording matches the Problem's "rather than the agent handling it".

3. **The previous review's item 3 is met (item 4).** The console sign-in claim now rests on the `console-sign-in` case in this recipe. It no longer rests on a citation alone.

4. **See Also points at a recipe not written yet (item 8), minor.** `oauth2-get-a-token-and-call-an-api-in-csharp` is parked (task 0458). `lint.py` allows the forward reference, and `site.py` shows the link as a planned title marked to come. It is a pointer, not a prerequisite. No change.

5. **Paragraph length (item 14), minor.** Four Discussion paragraphs run 59 to 63 words (the `start_server`, stand-in, cache and "tool answers only when `curl` ends" paragraphs). Each holds one idea and sits at the limit's "about". No change.

Items 1 to 3, 6, 7 and 9 to 13 pass:

- The Problem is in the reader's words and names both flows, and the Solution is the plainest call the two programs allow.
- The token cache inside the folder is needed to carry a token from one call to the next, and the prose says why.
- Every option used is explained as it is used here: `--oauth2-client-credentials`, `--oauth2-device`, `--oauth2-device-url`, `--oauth2-client-id`, `--oauth2-client-secret`, `--oauth2-token-cache`, `--cacert`, `-s` and `-S`.
- The `PathRefused` refusal says why it happens and how to avoid it.
- Every acronym is spelled out on first use. The voice is plain, with no exclamation marks, "simply" or "just".
- The recipe says when not to use it, and names what to use instead:
  - the device flow for an agent, where the person must sign in some other way;
  - `transfer`, which has no field for a flow;
  - `--oauth2-bearer`, for a token the agent already holds.
- The case ids and claims are specific enough to port.
