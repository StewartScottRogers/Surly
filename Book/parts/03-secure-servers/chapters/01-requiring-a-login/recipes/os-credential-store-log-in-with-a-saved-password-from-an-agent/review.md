<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: os-credential-store-log-in-with-a-saved-password-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), with `recipe.yml`, `recipe.adoc`, `log-in-from-the-store.cs` and `verified.yml` (verified 2026-12-11 on Windows, all eight cases pass, surl-mcp 0.1.18, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0). verify.py was not re-run: no case was changed, and only prose and the `exit-codes` metadata were edited. `lint.py` reports nothing for this recipe after the fixes.

1. Item 4 (fixed). The sentence "A refused login is an answer, not a tool error." had no case. The `saved-password-is-sent` case prints only the status code, not the tool's `isError`. Removed.
2. Item 7 (fixed). The Discussion said why `surl` refuses Basic over plain HTTP but did not name the loosening option. Added: the refusal is the default because Basic puts the password on the wire, and `surl`'s `--allow-plaintext-auth` turns it off. This repeats what <<http-refuse-a-password-in-clear>> says and its cases prove.
3. Item 9 (fixed). JSON was not spelled out. It is now "JavaScript Object Notation (JSON)", as in the rest of the book.
4. Item 14 (fixed). The `cmdkey` paragraph (73 words) and the `--digest` paragraph (65 words, 90 after fix 2) each covered two ideas. Each is now two paragraphs: saving and deleting the credential, then the name and a real password; Digest, then Basic and its refusal. Every Discussion paragraph is now 60 words or fewer.
5. Item 12 (fixed). `exit-codes` in `recipe.yml` was `[0]`, but the Discussion and the `no-such-credential` case cover `curl`'s exit `67`. It is now `[0, 67]`, which matches the console twin and the other agent recipes, where `exit-codes` lists `curl`'s exit codes inside the tool's answer.

No other findings. The Solution solves the Problem as stated, and the solution case checks that the password is not in the tool's answer. Each option (`--digest`, `--user-from-keychain`, `-sS`, `-w`) is explained for this recipe. The macOS, Linux and `cmdkey /pass` prompting claims are cited (curl-adr-1144, ms-cmdkey) rather than tested, and the Discussion says the cases run on Windows only. Item 13 is met: the recipe names the token case and links it, and it names the build runner as a place with no store to count on. No case was added or changed.
