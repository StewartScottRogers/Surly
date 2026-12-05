<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-list-tags-with-a-registry-token
Verdict: accept with fixes
Checked against Book/REVIEW.md, with surl 0.1.16 and curl 8.22.0 from .rel/p23 on windows, 2026-12-05: lint 0 findings, verify 9 of 9 cases pass (the 8 that were there and 1 added here), build.py completed.

## Findings

1. Fixed, and a case added (rubric 7): the Discussion did not say why the refusal without a token is the default or which option loosens it. Added the case `anonymous-needs-no-token`, a second server `open` with `--allow-anonymous`, two fixtures for its empty repository in `open-store/` (one `surl` holds a store: a second one on `store` exits 124), `--allow-anonymous` in `surl-options`, and one paragraph in the Discussion. The eight earlier cases are unchanged. The two new files appear in the Solution block's preparation lines, and `open-store/` is a new generated folder beside the recipe.
2. Fixed (rubric 4 and 5): "Every request under `/v2/` needs a Bearer token" was wider than the cases, which refuse only the tag list. It now says the tag list needs one. A probe also got 401 without a token from `/v2/` and from `/v2/demo/app/manifests/latest`; neither has a case.
3. Fixed (rubric 5): "The token endpoint is the one place that takes it" was wider than the case. It now reads "The place for it is the token endpoint."
4. Fixed (rubric 5): "the tags in lexical order whatever the order of `index.json`" rested on one order. It now says the order is lexical although `index.json` lists `latest` first.
5. Fixed (rubric 10): the reason given for using `https://` URLs ("because the token and the tag list are two separate HTTP requests") did not follow. It now says each of the two requests is in view.
6. Fixed (rubric 9): spelled out Portable Operating System Interface (POSIX) and Uniform Resource Locators (URLs).
7. Not fixed, outside this recipe: the printed `openssl` line, run as written in Git Bash on this machine with `/ucrt64/bin/openssl` and the p23 environment sourced, fails: Git Bash rewrites `-subj "/CN=127.0.0.1"` to `C:/Program Files/Git/CN=127.0.0.1`. It passes with `MSYS_NO_PATHCONV=1`, and verify.py passes because it does not run setup through Git Bash. The Solution tells Windows readers to use Git Bash for `tags.sh`. The line is a setup line that build.py prints, so this belongs to a factory task for the mechanic, who should check which other recipes share it.
8. Note on the earlier self-review: a token asked for with no scope is also 403 DENIED on the tag list (probed). The Discussion does not claim it and no case covers it.
9. `verified.yml` covers windows only.
