<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-skip-unchanged-files-with-etags-from-an-agent

Verdict: accept with fixes

Checked against surl and surl-mcp 0.1.16 (Surl commit d865bc0e1) and curl and curl-mcp 0.4.0-preview.8 (Curl commit e3ec942795), the .rel/p23 pins, on windows, 2026-12-05: verify.py reports verified, 5 of 5 cases pass; lint.py reports 0 findings. A throwaway copy of sync.cs, run with the changed (twice), deleted and no-fail arguments, printed the tag files after each run.

## Findings

1. Fixed in recipe.adoc: "With `-f`, an agent reads the `exitCode` of `22` as gone on the server" was unsafe. Exit 22 covers any status of 400 or above, so an agent following it could delete a good copy after a refusal or a server error. The sentence now requires `404` in `standardOutput` as well, and cites curl-manual.
2. Fixed in recipe.adoc: "`-f` makes `curl` exit `22` before it writes anything" overstated it, since `-w` still prints `404`. It now says "without writing the copy".
3. Fixed in recipe.adoc: the ETag was called "a validator that changes whenever the file does", a universal claim with no case. It now reads "a validator that names one version of the file".
4. Fixed in recipe.adoc: the remark that a date counts whole seconds has no case; it now cites rfc9110.
5. Noted, no change: in the probe, a rewrite of the same length as the original also gave `a.txt` a new tag and a 200, and the saved tag file was left as it was after the 404, with and without `-f`. The recipe claims neither, so no case was added.
6. Noted, no change: "with no body" for the HEAD and the 304 is not asserted by the `tags` case; it is HTTP behaviour under rfc9110. The `written-to-disk` case shows that `b.txt` keeps its text through two 304 answers.

No cases were added or changed. verify.py was run once and rewrote verified.yml.
