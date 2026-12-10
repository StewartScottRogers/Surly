<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: abfs-read-and-write-a-data-lake-file

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (all twelve questions), `recipe.yml`, `recipe.adoc`, the generated Solution block and `verified.yml` (all 12 cases pass, surl 0.1.18, Windows, 2026-12-10); `lint.py` reports 0 findings after the fixes below. `verify.py` was not re-run: no case or fixture changed.

1. Fixed (rubric 1, 8). The Solution said "Stop each with Ctrl+C", but the Solution block starts one server. Now "Stop `surl` with Ctrl+C".
2. Fixed (rubric 4, 5). "never the key, so nothing secret crosses the wire" went beyond case `signed-not-sent`, which checks only the `Authorization: SharedKey lake:` prefix. Now says the signature stands in place of the key, which Shared Key computes and never sends, cited to `azure-datalake-api`.
3. Fixed (rubric 4, 6). `--allow-plaintext-auth` was said to make `surl` check "passwords and tokens sent in clear". No case sends a password in clear, and Shared Key works over plain HTTP without the option (`solution`, `signed-not-sent`). Narrowed to "a token sent in clear", which `token-in-clear-allowed` proves.
4. Fixed (rubric 7). The upload refusal did not say that refusing writes is the default. Now: "`surl` takes no writes unless told to, and `--allow-uploads` is what lets it take this one", backed by `uploads-off`.
5. Not fixed, not blocking (rubric 3). The `main` server, which is the Solution's command, carries `--user :t0ken-abc` only so that `token-in-clear-refused` has a token to refuse. The reader's problem needs only the account key. The Discussion explains the extra account, so the recipe stays correct. Moving that case to its own server would trim the Solution, but that changes the specification, so it is left to the author.

No cases were added or changed. Acronyms (URL, HTTP, REST, API, TLS) are spelled out on first use. There is no "just", "simply" or exclamation mark. Both See Also targets exist.
