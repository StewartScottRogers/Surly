<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-refuse-an-oversized-request-head

Verdict: accept with fixes

Checked against Book/REVIEW.md and the pinned releases in `.rel/p23` (surl 0.1.16, Surl release v0.1.16; curl 8.22.0, Curl release v0.4.0-preview.8) on windows, 2026-12-04: lint reports 0 findings and `verify.py` passes all 8 cases after the changes below. Linux and macOS were not run.

## Findings

1. Fixed. The Discussion said the body of the `431` repeats the status line, but no case read the body. **Added a case**, `body-repeats-the-status`, which expects `431 Request Header Fields Too Large` and a newline. No existing case was changed.
2. Fixed. "Since one `surl` holds a folder at a time" had no case. I removed the clause from the Discussion. (By hand, a second `surl` on a folder in use exits 124, "Directory site is in use by another surl process".)
3. Fixed. "Whatever the request asks for" claimed more than one request for one file shows. Reworded to say only that the file being there does not save the request.
4. Fixed. The recipe named no source for `431`, and `rfc6585` is now in the bibliography. Cited it in the Discussion and See Also, spelled out Request for Comments (RFC), and added `rfc6585` to `references:` in `recipe.yml`.
5. Fixed. The Discussion did not say how to loosen the limit. Added: give a larger size, or `0`.
6. Fixed. Spelled out kibibyte (KiB) at its first use in the Discussion, and cited `curl-manual` for `-f` exiting 22 on a status of 400 or more.
7. Left as is. The 1 KiB boundary is not tested to the byte: the head's length depends on the port in `Host`, so the cases keep a margin (600 and 1,200 bytes of cookie). The 100k default and "`0` means no limit" rest on `surl --aihelp limits`, not on a request.
8. Left for the mechanic or author. The generated Solution block writes both cookie files with `printf` and a literal run of `x`, so the one command that answers the Problem sits under a wall of text. A schema or build way to describe a repeated character in a fixture would fix it; the prose cannot.
