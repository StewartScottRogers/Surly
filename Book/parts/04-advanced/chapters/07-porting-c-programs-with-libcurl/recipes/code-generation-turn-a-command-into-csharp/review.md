<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: code-generation-turn-a-command-into-csharp

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `recipe.yml`, `recipe.adoc` and `verified.yml` (status `verified`, all 25 cases pass, surl 0.1.18 and curl 8.23.0, Windows only, 2026-12-11). I did not re-run `verify.py`: no case changed. `lint.py` exits 0 after the fixes. Its only notes for this recipe are the two cross-references to recipes not written yet (see finding 7).

1. **Fixed (item 9).** URL was not spelled out. Its first use in the Discussion (the `get.ps1` paragraph) now reads "Uniform Resource Locator (URL)".
2. **Fixed (item 9).** HTTP was not spelled out. Its first use (the `-f` paragraph) now reads "Hypertext Transfer Protocol (HTTP) error".
3. **Fixed (item 14).** The login paragraph ran to 71 words. It is now two paragraphs: what the generated code writes for a login, then what `curl --digest` did here.
4. **Fixed (items 4 and 5).** Two claims had no case or citation:
   - "50 redirects, `curl`'s limit" now cites `<<curl-manual>>`.
   - "Digest, which never sends the password" now cites `<<rfc7616>>`. The key is already in the bibliography; I added it to `references:` in `recipe.yml`.
   - No case was changed or added.
5. **Not fixed, minor (item 7).** The Discussion says `surl` refuses an anonymous `POST` with 401, and refuses a Basic login over `http` with 403. For each refusal it says why. It does not name what gets past it:
   - For the 401: an account on the server and `-u` on the command.
   - For the 403: Digest, which the See Also already points to, or the same login over `https`.
   - What would satisfy it: one sentence for each, backed by a case, or a pointer to a recipe that has one. Code generation, not the refusals, is the subject here, so this does not hold the recipe back.
6. **Note (item 4).** `<<rfc9110>>` is cited after "it wants a login before it takes a `POST`". RFC 9110 defines the 401 status, not `surl`'s rule. The rule is stated by case `post-with-a-header`, so the citation stands only for the status code. It would read better moved to sit right after "401 Unauthorized".
7. **Note (item 8).** `<<code-generation-turn-a-command-into-csharp-in-csharp>>` and `<<…-from-an-agent>>` point to recipes not written yet. They are planned as Backlog tasks 0469 and 0513, and the site marks such links "to come". The recipe reads alone without them.
8. **Note.** The cases have run only on Windows, as the header comment in `recipe.yml` says. They also need `dotnet` and `pwsh`. The Linux and macOS runs are still owed before the recipe is `published`.

Items 1 to 3 and 10 to 13 pass:
- **Fit.** The Solution is the two options and nothing more.
- **Problem.** It is in the reader's words, and the title and first sentence find it.
- **Machine.** The case ids and regexes are specific enough to port from.
- **When not to use it.** The Discussion names the C# test recipe and the HAR (HTTP Archive) recipe.
- **Voice.** No "simply", "just" or exclamation marks.
