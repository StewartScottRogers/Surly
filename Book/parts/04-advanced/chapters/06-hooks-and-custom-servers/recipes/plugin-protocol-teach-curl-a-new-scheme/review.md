<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: plugin-protocol-teach-curl-a-new-scheme

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `Book/AI.md`, `recipe.yml`, `recipe.adoc` and `verified.yml` (status verified, 2026-12-11, Surl 0.1.18, Curl 8.23.0, Windows only, all 13 cases pass). I did not re-run `verify.py`.

1. Item 4, fixed. The Discussion said `Accept` and `Accept-Language` are let through. Only `Accept` has a case. Now it says "A header that only says what the client accepts, such as `Accept`".
2. Item 14, fixed. The `-H` paragraph held three ideas in about 63 words. Split: the `-s` and `-S` sentence is now its own paragraph.
3. Item 10, fixed. `vault://alice@127.0.0.1:{port}/` showed an AsciiDoc attribute reference in prose, which may render as nothing or as `{port}`. Now `:8080`.
4. Item 5, no change, for the author. "The helper does not see" the `Accept` header: the case `accept-header-is-let-through` claims it, but only the exit code and body are checked. Either add a helper-side check or say only "is let through".
5. Item 5, no change, for the author. The Discussion says the `error` message is printed after the helper's file name, "which on Windows ends in `.cmd`". The case checks only `: the vault has no reports/q4.txt`. The claim about `.cmd` is a restatement of how the file is named, not of a case.
6. Item 4, no change. "Elsewhere the sh script is the helper itself" and the `PATH` search rules (lowercased scheme, RFC 3986 form) are cited to `curl-adr-1142`, not cased. `verified.yml` lists Windows only, so the non-Windows path is not yet proven by a recorded run. Re-verify on Linux and macOS when CI next runs.
7. Items 1, 2, 3, 6, 7, 8, 9, 11, 12, 13: no finding. The Solution does what the Problem asks, with an upload case beside it. Every option used (`-s`, `-S`, `-T`, `-d`, `-u`, `-x`, `--noproxy`, `-H`, and the three `surl` options) is explained as used here. Refusals (`-u`, `-x`, `-H`, cmd.exe metacharacters) say why and name `--noproxy "*"` as the loosening. The closing paragraph says when this is the wrong recipe and links `surl-serve-your-own-protocol-in-process`. Acronyms are spelled out on first use. The case claims are specific enough to port from.

No case was changed or added.
