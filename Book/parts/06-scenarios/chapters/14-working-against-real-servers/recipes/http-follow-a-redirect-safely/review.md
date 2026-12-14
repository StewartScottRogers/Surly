<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-follow-a-redirect-safely

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the generated Solution and claims blocks, `lint.py` (0 findings), and `verify.py` with the `.rel/p36` pins (Surl 0.1.18, the pinned Curl) on Windows: `verified`, both before and after the changes below. `build.py --only` rendered the recipe. Linux and macOS were not run.

## Findings

All fixed by the reviewer.

1. **Added a case (items 4 and 5).** The Discussion said "the `=` means only these", and no case showed what happens without it. Added `proto-redir-without-equals-still-allows-ftp`: `--proto-redir http,https` still follows the redirect to `ftp`, exit `0`. The Discussion now says so. No existing case was changed.
2. **Item 5.** "`--proto-redir =https` refuses a step down to plain `http`": the case starts on `http`, so it is not a step down. Now "refuses every redirect to a plain `http` address".
3. **Item 5.** "A redirect to a server that wants the login ends there in `401`" was not true of the same server, which gets the login. Now "another server".
4. **Item 10.** "The first one chooses who receives your password" was unclear. Now "each of them chooses who receives your password next".
5. **Item 1.** The Solution sentence did not answer the third part of the Problem, the login. It now says to leave `--location-trusted` off.
6. **Item 3.** The first Solution command discards its output, so it does not "show" that `surl` serves the file. Now "checks".
7. **Item 8.** The login cases need a second `surl` that the Solution does not start, and the Discussion did not give its command. Added it, and `kill %3`.
8. **Item 14.** Split the two paragraphs over 60 words (the stand-in, and the real server), and the scheme paragraph, which finding 1 made longer.
