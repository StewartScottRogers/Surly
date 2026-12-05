<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sftp-upload-with-a-read-callback

Verdict: accept with fixes

Checked against `recipe.yml`, `recipe.adoc`, `upload.cs`, `verified.yml` and `Book/REVIEW.md`; `verify.py` re-run on 2026-12-05 on windows with the pins of `.rel/p23` (surl 0.1.16, Surly.Libcurl 0.4.0-preview.8, dotnet 11.0.100): verified, which rewrote `verified.yml`. `lint.py` was run after the fixes; `build.py` was not.

## Findings

1. Fixed: Secure Shell (SSH) and Secure Hash Algorithm (SHA-256) were not spelled out.
2. Fixed: the Discussion named `Url`, `Upload` and `InfilesizeLarge` without saying (or, for `Url`, naming) what each does here.
3. Fixed: "The port is the same program" now says the port adds a usage check that exits 2. The C listing has none.
4. Fixed: "the hash stays the same from one start to the next" had no case (no server is restarted). It now says the pin can be taken from the key's public half before the server starts, which `setup` does.
5. Fixed: the Discussion called `rekeyed` and `readonly` "the same server" with one change. Neither has `--directory store`. The prose now says so for `readonly` and describes `rekeyed` by what it shares.
6. Not changed: because `readonly` differs from `main` in two options, `uploads-off` alone does not show which one causes the refusal. Checked by hand with surl 0.1.16: with `--directory store` and no `--allow-uploads` the program exits 9, Access denied to remote resource; with `--allow-uploads` and no `--directory` it uploads and exits 0. The recipe's claim holds. No case added or changed.
7. Note: `verify.py` does not compile the C listing, and this review did not either.
