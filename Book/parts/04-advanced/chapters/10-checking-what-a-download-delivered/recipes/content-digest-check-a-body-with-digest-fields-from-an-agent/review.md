<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: content-digest-check-a-body-with-digest-fields-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14), recipe.yml, recipe.adoc, digest-agent.cs and verified.yml, with a fresh `verify.py` run on Windows against the p33 pins (surl-mcp 0.1.18, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0): all 11 cases pass, the new one included.

1. Item 4 and 12, case added. The Discussion says the agent reports `checked` for `sha-256` or `sha-512`, and `digest-server.py` already served `/report-sha512.json`, but no case fetched it, so the claim that `curl` checks SHA-512 had no case. I added case `sha512` to recipe.yml and the matching `sha512` scenario to digest-agent.cs (one switch arm and one usage line). It passes: exitCode 0, 35 bytes kept, `checked, Content-Digest sha-512=:...:`. No existing case was changed.
2. Item 4, fixed. The Discussion said `surl` "does not check one it is sent". No case here shows that, and the paragraph's point (no digest sent, no way to add a header) stands without it. I removed the clause.
3. Item 9, fixed. `md5` now reads "`md5` (Message Digest 5)" on first use. SHA is spelled out where SHA-256 first appears, so SHA-512 needs nothing more.
4. Item 14, fixed. Two paragraphs were over 60 words: the opening one (62) and the download one (65). I split each where its second idea starts: the Structured Fields format, and what `standardError` names. Every Discussion paragraph is now 60 words or fewer.
5. Item 4, left as is. "`-f` fails an error status before any body is checked" points at the console twin's case `missing-report` (exit 22, before any body is checked) and does not repeat that case here. That is a pointer to a proved case, not a guess. Nothing to fix.
6. Item 8, left as is. See Also links `content-digest-check-a-body-with-digest-fields-in-csharp`, which does not exist yet: its task is parked (Factory/Tasks/Parked/0455). Lint warns, the site shows it as "to come", and the recipe reads fine without it.
7. Items 1, 2, 3, 6, 7, 10, 11 and 13 pass with no finding. The Solution does what the Problem asks: the order goes out with both digest fields, and the agent refuses an answer that does not match. Every option is explained for this use. The refusal (exit 56) and its kind `CurlExit` are explained, and so is why `transfer` cannot do the check. The section on what exitCode 0 does not prove (`md5`, no digest, `surl`) is honest. The when-not-to-use pointer is to `checksum-verify-a-download-against-its-digest-from-an-agent`, and the voice is right.
8. Platform note, no fix. verified.yml covers Windows only, as the specification's header comment says. Linux and macOS runs are still owed before this recipe can count as verified on all three platforms.
