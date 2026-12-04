<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-keep-mail-across-restarts-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, keep-mail.cs and verify.py on 2026-12-03 with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (pins .rel/p23): 9 of 9 cases pass on windows; lint.py reports no findings. The seven original cases are unchanged.

## Findings
1. Added case (rubric 4): `directory-missing`, with a `missing` mode in keep-mail.cs. The Discussion said the folder must exist and no case showed it. A missing folder gives `SurlServerStartException`, `CouldNotReadFile` (37). Fixed, and the Discussion says so.
2. Added case (rubric 4 and 5): `same-message-same-validity`, with a `same` mode in keep-mail.cs. "A client that remembers UIDs need not start over" also depends on `UIDVALIDITY`, which nothing checked, and "the exact bytes" were never compared across the restart. Both hold. The Discussion now says so and names `SurlMailboxInfo`; the type is added to `api-types`. keep-mail.cs also gained the `Inbox` and `Bytes` helpers, and `Unseen` now uses `Inbox`.
3. Fixed (rubric 2): the Problem assumed the reader had already chosen `DataDirectory`. It now states the need: mail from a `Surl.Api` server surviving a restart.
4. Fixed (rubric 9): "URL" is now spelled out on first use.
5. Fixed (rubric 6): the Discussion now names the fetch that sets `\Seen`, `INBOX;UID=1;SECTION=TEXT`.
6. Fixed (rubric 7): the refusal of a second server now says why, and what to do instead (give it a folder of its own).
7. Fixed (rubric 5 and 8): "A console run stops the server outright, which is the harder test" needed the console recipe to make sense. The Discussion now says this program shows nothing about a killed server and points to the console recipe. "Stale lock" is now "the lock file left behind". The sentence about the temporary path in `Lines` is reworded.
8. Fixed: `rfc9051` was cited but missing from `references` in recipe.yml.
9. Left as is: the `on-disk` claim ends "the stale lock is no obstacle to a restart", but its mode does not restart. The `solution` case does restart on a disposed server's folder, so the statement is covered there.
10. Left as is: the `directory-in-use` claim gives the number 124, while the program prints only the name `DataDirectoryInUse`. A probe run during this review printed 124, and the console recipe asserts exit 124.
