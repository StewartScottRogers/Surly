<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-test-a-shared-team-folder-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `team-folder.cs`, `verified.yml`, the console twin `imap-test-a-shared-team-folder`, `verify.py` on windows with `.rel/p26/env.sh` (3 of 3 cases passed: surl-mcp 0.1.16; curl-mcp from release v0.4.0-preview.11, reporting 0.4.0.0; ModelContextProtocol.Core 2.4.0; dotnet 11.0.100), `lint.py`, and the tool sources for `seed_mail` and `list_messages` in `.rel/p25/src/Surl`. `build.py` was not run. `Book/build/packages.yml` and `mcp.json` still pin curl-mcp at 0.4.0-preview.8, which this run did not test.

## Findings

All fixes are in `recipe.adoc`.

1. Fixed (rubric 6). Bob's fetch URL, `;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)`, was not explained. It is now.
2. Fixed (rubric 9). Uniform Resource Locator (URL) and unique identifier (UID) are spelled out on first use.
3. Fixed in the prose. `STORE 1` and `* SEARCH 1` use message sequence numbers, not UIDs. The Discussion now says so. The claim of case `solution` still says "SEARCH FLAGGED finds UID 1"; it is true here (one message, none removed, and `list_messages` shows UID 1) but loosely worded. The case is unchanged.
4. Fixed (rubric 4). Removed three statements no case here proves: that `curl` will not convert line ends on an append (now a pointer to the console recipe, which tests it), that the read as Carol is "a tool error" (the program does not print it), and that `list_messages` sets no flag (the tool's description says so, but the message already has `\Seen` before the call).
5. Fixed (rubric 5). "They use it as equals" went further than the test, in which only Ann appends and only Bob flags. The sentence now says what was shown.
6. Fixed. `seed_mail` was said to deliver "as SMTP would", yet the console recipe shows SMTP accepting mail to `team@example.com` and discarding it, while `seed_mail` refuses it. The sentence now says only that no SMTP session is involved.
7. Fixed (rubric 7). The refusal to Carol now names the loosening: add `carol@example.com` to the members in `--shared-folder`. This is a reading of the option; no case shows it.
8. Fixed. The program's exit codes were not explained. The `non-member` and `seed` branches return `1` unconditionally, so their printed lines carry the proof.
9. Fixed. "`-u` is each member's login" also covered Carol, who is not a member.

## Cases

None added and none changed.
