<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: privacy-pass-answer-a-private-token-challenge

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run. The stand-in cases need `python3` on PATH; here it was a copy of python.exe in a temporary environment.

1. Removed "and has not taken before" (no case).
2. Added how to stop the stand-in.
3. Left: the Solution caption says "`surl` prints that it is listening" though no `surl` runs (build.py).

## Earlier review

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, using `recipe.yml` (16 cases), `recipe.adoc`, the generated `.generated/solution.adoc` and `verified.yml`. `lint.py` exits 0; its only warnings are the two planned See Also recipes. I re-ran `python3 Book/build/verify.py privacy-pass-answer-a-private-token-challenge` with the pins in `.rel/p33` (Curl 8.23.0, Windows): status verified, all 16 cases pass. No case was changed or added.

The earlier review's blocking finding is fixed. The stand-in now opens both ports before it makes its key, so a `curl` started right after it waits and is not refused. The fixture's header comment and the Discussion both say so.

1. **Item 14, fixed by the reviewer.** The stand-in paragraph was 78 words. I split it after "on ports 8080 and 8081." The start-up delay is now a paragraph of its own, beginning "The stand-in makes a fresh RSA key each time it starts". No other paragraph is over 54 words.
2. **Items 1 and 8, mechanic, still open.** The caption under the Solution block says "`surl` prints that it is listening, then `curl` prints what it got". No `surl` runs in this recipe, and the stand-in prints nothing. The caption comes from `build/build.py`, which writes it for any Solution that has servers. To fix it, a factory task should make the caption name the program that is started, or leave the caption out for a stand-in. The recipe itself needs no change.

Not findings:

- `verified.yml` lists Windows only. The `recipe.yml` header says so.
- The two See Also links to the C# and agent twins point at planned recipes. The site shows them as to come.
- "`curl` holds the first answer until it knows whether to answer it" explains why `-i` writes only the 200. `include-shows-the-kept-answer` backs it.

The other items pass:

- **Fitness (1 to 3).** The Solution is one option and one URL. The Problem is in the reader's words and does not name the option. Every other option appears in a case.
- **Truth (4 and 5).** Every claim maps to a case:
  - the challenge-and-retry flow: `challenge-answered`;
  - what the token holds: `token-contents`;
  - issuer discovery: `issuer-origin-discovers`;
  - what `-v` shows and leaves out: the three `verbose-` cases;
  - what `-i` keeps: `include-shows-the-kept-answer`;
  - one token per URL: `one-token-per-url`;
  - no challenge, no issuer: `no-challenge-no-issuer`;
  - each exit code, 0, 2, 7, 8, 22 and 67: its own case.

  The unlinkability claim and the PSS and SHA-384 details cite `rfc9576` and `rfc9578`.
- **Options (6).** Each option is described for this recipe: `--privacy-pass`, `-s`, `-S`, `-f`, `-i`, `-v`, `-o` and `--extended-help`.
- **Refusals (7).** The Discussion says why the 401 is the default: the origin challenges every request without a good token. It names what changes that: `--privacy-pass`, and `/open/` on the stand-in.
- **Reader (8 to 10).** The recipe reads on its own. These are spelled out on first use: URL, RSA, PSS, SHA-384 and HTTPS. The voice is plain. There are no exclamation marks, and no "simply" or "just".
- **Machine (11 and 12).** The Problem is enough to choose the recipe from the index. The case ids and claims are specific enough to port.
- **When not to use it (13).** The Discussion links `http-require-a-login` and `oauth2-get-a-token-and-call-an-api`, and both exist.
