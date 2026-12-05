<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-abort-from-a-progress-callback
Verdict: accept with fixes
Checked against surl 0.1.16, Surly.Libcurl 0.4.0-preview.8 and dotnet 11.0.100 on Windows (`lint.py`: 0 findings; `verify.py`: broken, 4 of 6 pass, `solution` and `called-during-the-hold` fail), plus one probe outside the recipe: upstream libcurl 8.21.0 (Git for Windows' `libcurl-4.dll`, driven from Python with the same callback test) against the `hung.bin` fault rule.

## Findings

1. **The recipe is broken, and the fault is the program's.** The two failing cases claim `0 of 1000000 bytes`. The upstream probe printed `giving up after 2 s with 0 of 1000000 bytes`, result 42. The port prints `0 of 0 bytes` with the same code. The claims follow libcurl, as the Problem asks, and the Discussion states the port's difference. The recipe must not be published as passing until Curl is fixed. For a verifier, not the author: record `program: curl` in `Factory/Faults.yml` and run `verify.py --program-tasks`. The question is already in `Factory/Decisions-Inbox.md`.
2. The Solution block creates `held/hung.bin`, which the Solution's own command does not use; only `called-during-the-hold` does. It comes from `setup`, and the Discussion says what the second server is for. No change asked.
3. The Solution's expected output shows libcurl's `0 of 1000000 bytes`, which a reader on 0.4.0-preview.8 will not see. The generated warning and the Discussion both say so. No change asked.
4. The two start-up warnings (`--allow-anonymous`, `--fault`) have no case. No change asked.
5. The C listing is not compiled by `verify.py`, and was not compiled here. The upstream probe reproduces its callback test, not the listing itself.

The earlier review's findings 1 to 4 are dealt with: the false reason about the size is gone, the `CURLOPT_TIMEOUT` clause and "about once a second" are removed, and `called-during-the-hold` now differs from `solution` by using a hold longer than the case may run.

## Minor fixes made

* `recipe.adoc`: spelled out Uniform Resource Locator (URL) on first use (rubric 9).
* `recipe.adoc`: removed "every time" after the 3-second wait; no case claims it for every download (rubric 5).

No case was added or changed.
