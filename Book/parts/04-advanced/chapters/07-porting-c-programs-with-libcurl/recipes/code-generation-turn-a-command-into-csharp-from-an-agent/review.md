<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: code-generation-turn-a-command-into-csharp-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `verified.yml` (all eight cases `pass` on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18) and `code-generation.cs`, and running `build/lint.py` after the fixes. verify.py was not re-run, because only prose changed.

1. Item 7, fixed. The `post-with-a-header` paragraph gave the 401 Unauthorized but did not say why refusing is the default or which option loosens it. Added: every HTTP method other than `GET` and `HEAD` needs a login by default, so a client nobody checked cannot write, and `--allow-anonymous` in `start_server`'s `arguments` would loosen that (`<<surl-readme>>`, already in `references`). This rests on the citation and on the console recipes that test `--allow-anonymous`; this recipe has no case for it.
2. Exit codes, fixed. The Discussion did not explain why the 401 case ends with `exitCode` 0. Split the paragraph and added "The refusal is still an answer, so `exitCode` is 0", which restates the `post-with-a-header` case. Both new paragraphs are under 60 words (item 14).
3. Item 9, fixed. "UTF-8" was not spelled out. It now reads "its bytes in UTF-8 (8-bit Unicode Transformation Format)".
4. Item 4, a note, not changed. "the code sends the request `curl` sent, refusal and all" is not run here. Running the generated code belongs to the console recipe. The sentence restates the `post.cs` content that the case checks, so it is left as it is.
5. Lint, a note, not changed. The See Also link `<<code-generation-turn-a-command-into-csharp-in-csharp>>` points at a recipe not written yet. The site shows it as "to come", so it is left for that recipe to fill.

Items 1–3, 5, 6, 8 and 10–14 pass as written. The Problem is the reader's own, and the Solution solves it exactly. `-s` is explained, and it serves the reader, not the test. Each option has its meaning here. The "never" for Digest cites `<<rfc7616>>`. Every paragraph is 60 words or fewer. The recipe names the HAR recipe and the `transfer` tool for when it is the wrong choice. Each case id and claim gives exact file contents and fields, so a port could implement from them. No cases were added or changed.
