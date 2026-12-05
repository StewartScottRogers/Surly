<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-list-tags-with-a-registry-token-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, with surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0 and dotnet 11.0.100 from .rel/p23 on windows, 2026-12-05: lint 0 findings, verify 7 of 7 cases pass (the 6 that were there and 1 added here), build.py --only rendered the recipe (a whole-book build did not finish within 480 seconds and was stopped).

## Findings

1. Fixed, and a case added (rubric 7): the Discussion did not say why the refusal without a token is the default or which option loosens it. Added the case `anonymous-needs-no-token`, an `anonymous` argument in `list-tags.cs` that starts the registry with `--allow-anonymous` in place of `--user`, and one paragraph in the Discussion. The six earlier cases are unchanged.
2. Fixed (rubric 4 and 5): "The token endpoint is the one place that takes it" was wider than the cases. It now reads "The place for it is the token endpoint."
3. Fixed (rubric 5): "in lexical order whatever the order of `index.json`" rested on one order. It now says the order is lexical although `index.json` lists `latest` first.
4. Fixed (rubric 5): the reason given for using `https://` ("since the token and the tag list are two separate HTTP requests") did not follow. It now says each of the two requests is in view. Spelled out Uniform Resource Locators (URLs) there (rubric 9).
5. Fixed (rubric 6 and 12): the Discussion did not say what the program's exit codes mean, or that it reads the text from `standardOutput.content`. Added both. Added one sentence saying the tag list needs a Bearer token.
6. Not fixed, outside a reviewer's minor fix: the printed `openssl` line, run in Git Bash on this machine with `/ucrt64/bin/openssl` and the p23 environment sourced, exits 1 because Git Bash rewrites `-subj "/CN=127.0.0.1"` to `C:/Program Files/Git/CN=127.0.0.1`. `verify.py` passes the case, and `run.ps1` runs the line through `cmd`. The line is a setup line that `build.py` prints, so it belongs to a factory task for the mechanic, who should check which other recipes share it. The review of `oci-list-tags-with-a-registry-token` reports the same.
7. `verified.yml` covers windows only.
