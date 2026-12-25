<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-issue-tokens-from-surl-in-csharp

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- Fixed, untrue: a server with no account "serves a GET to anyone"; it serves one that carries no token.
- Fixed: the program left its folder of cached tokens in the temporary folder.
- Fixed: the plain `http` refusal had no source here; it now points to the console recipe's case, and says what `OAuth2AllowPlainHttp` gives up.
- Open, minor: no case sets `OAuth2AllowPlainHttp`; the property was checked in Surl.Api's documentation file only.
- Linux and macOS have not been run.
