<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-test-a-shared-team-folder-in-csharp

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (all twelve points), `Book/AI.md`, `recipe.yml`, `recipe.adoc`, `team-folder.cs` and `verified.yml`; `verify.py` re-run on windows with the newest `.rel/p*/env.sh`: verified, 3 of 3 cases pass (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11). This review replaces an earlier one written for an older revision (with a hand-rolled `STORE` and an SMTP listener); those findings no longer apply, since `STORE` now goes through `CustomRequest`, the SMTP listener is gone, and the Discussion covers the loosening option and the exit codes.

No case added, no case changed.

## Fixes made

1. In the Discussion, the sentence on sequence numbers versus UIDs and `UID STORE` had no case behind it (rubric 4, 5). Added the `<<rfc9051>>` citation and a plain statement that no case here runs `UID STORE` or removes a message, so the sentence reads as the protocol's rule and not as something the test proved.

## Findings

2. Fitness (1 to 3) is met. The Problem is the reader's, and the solution is the shortest the two libraries offer: one `CurlClient`, `PUT` for `APPEND`, `GET` for fetch and search, `CustomRequest` for `STORE`. No option is there only to pass the test.
3. Truth (4 to 7) is met. Each Discussion claim maps to the `solution`, `non-member` or `deliver` case. The `non-member` refusal says why (carol is not a member) and what loosens it (add her to the `team=` entry). Remaining small statements (an upload "states the message's size first") describe the protocol and are low risk; left as written.
4. Reader (8 to 10) is met. IMAP, URL and UID are spelled out on first use; the three sibling recipes are pointers in See Also only; no exclamation marks, "simply" or "just".
5. Machine (11, 12) is met. Case ids are specific, and the solution claim names message number versus UID.
