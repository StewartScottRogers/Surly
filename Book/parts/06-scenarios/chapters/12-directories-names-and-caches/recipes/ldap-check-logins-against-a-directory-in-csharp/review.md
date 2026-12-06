<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ldap-check-logins-against-a-directory-in-csharp
Verdict: accept with fixes

Checked against Book/REVIEW.md, by a fresh reviewer run, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified on windows, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11, 5 of 5 cases pass). I did not re-run verify.py. This replaces an earlier send-back review of an older draft; its findings (uncased StartTLS, first-line, Accounts-versus-entry-password and Timeout claims, and the bundled refusal case) no longer apply: those claims are gone and the refusals are three cases.

## Minor fixes made (prose only, no case touched)

1. Discussion: the web server's `ops` account was introduced twice. The second mention is now "This recipe does not log in as `ops`."
2. Discussion: "a password the directory does not confirm for a name it does hold is not guessed at ... and nothing looser" was muddled (the web server holds no account for alice; the directory does). Now: "a password the directory does not confirm for a name it holds gets no access either; the three cases show these refusals and no others."

## Findings for the author

3. Rubric 3. The web server's `ops` account is used by no case; the Discussion admits the recipe never logs in as it. If it is not needed to switch on authentication, remove it from program.cs and the Discussion; if it is needed, say so in one sentence. I did not change it, as that would change the program the cases run.
4. Rubric 7. The Discussion says the refusals are the default but names no loosening option, and says nothing of why an unknown login is refused. I did not invent one. Satisfy: one sentence from the Surl README on what would admit an unknown or unconfirmed login, or say that this recipe shows none.
5. Rubric 5. "The directory's exchange ends after the HTTP response is sent" is a claim with no case of its own; it is only implied by the wait in `events`. Satisfy: soften to "the test waits for it" or add a case.
6. Verified on Windows only; the recipe is not claimed beyond that, so no action beyond the next cross-platform verify.

Checked and fine: Problem and title are findable and in the reader's words (1, 2, 11); every other claim has a case, including the three 401s and the event order (4, 12); acronyms are spelled out on first use (9); no exclamation marks, "simply" or "just" (10); every See Also key and bibliography key exists, and the recipe reads alone (8).
