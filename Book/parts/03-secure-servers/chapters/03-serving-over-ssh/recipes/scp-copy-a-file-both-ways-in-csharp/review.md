<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: scp-copy-a-file-both-ways-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, with `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml` (`verified`, 2026-12-10, Windows, Surl.Api 0.1.18 and Curl.Api 0.4.0-preview.16, all five cases pass). After the fixes below, all five scenarios were run again from a scratch copy of `program.cs` with the `.rel/p32` pins, and each printed exactly what its case expects; `lint.py` reports nothing for this recipe. No cases were changed and none added.

1. **Fixed: the `wrong-password` scenario was the `default` branch (items 12; readable code).** `program.cs` ran the wrong-password download for any argument it did not know, so a typo in a scenario name passed for a login failure. It is now `case "wrong-password":`, and `default` writes `unknown scenario: <name>` to standard error and returns 2. Output for the five cases is unchanged (re-run, above); `bogus` now exits 2.

2. **Fixed: URL not spelled out (item 9).** "a plain URL" now reads "a plain Uniform Resource Locator (URL)". SCP, SSH, HTTP and SHA-256 were already spelled out on first use.

3. **Fixed: a claim about `curl` with no case here (items 4, 8).** "the code `curl` exits with" for code 60 now points to <<scp-pin-the-host-key>>, whose `wrong-pin` case shows `curl` exiting 60. The claim is a pointer, not a prerequisite.

4. **Noted, no change: SCP sends the length first (item 4).** "SCP announces the file's length before the data" is a protocol fact without its own case; SCP has no RFC to cite. The sentence only explains why a byte-array `Body` works, which the `solution` case shows, so it stays.

5. **The rest passes.** The Solution uploads, reads the server's copy, downloads and compares, with the host key pinned and the login given (items 1, 3: no option is there only for the test). The Problem names SCP, SSH, both libraries and both checks, so the title and first sentence find it (items 2, 11). Every Discussion claim maps to a case: `download`, `wrong-pin` (60), `wrong-password` (67), `uploads-off` (25) (items 4, 5). `AllowUploads` is named with its console option `--allow-uploads`, its read-only default and the `UploadFailed` refusal when it is off (items 6, 7). The recipe stands alone and the voice is plain, with no exclamation marks, "simply" or "just" (items 8, 10). The case claims give the exception code and enum name for each failure, enough for a port (item 12).
