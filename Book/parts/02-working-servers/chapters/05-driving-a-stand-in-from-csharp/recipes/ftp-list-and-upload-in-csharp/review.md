<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-list-and-upload-in-csharp

Verdict: accept with fixes

Checked against: `Book/REVIEW.md`; `recipe.yml`, `recipe.adoc`, `list-and-upload.cs` and `verified.yml`; the console, agent and create-folders C# sibling recipes; `Curl.Api.xml` from Surly.Curl.Api 0.4.0-preview.8. After the fixes, on windows on 2026-12-03 with dotnet 11.0.100, Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8: `lint.py` 0 findings, `verify.py ftp-list-and-upload-in-csharp` verified with 8 of 8 cases passing, `build.py` completed.

## Findings

All were fixed in this review.

1. False claim: the Discussion said `Curl.Api` has no names-only listing. `CurlFtpOptions.ListOnly` is `curl -l`. Replaced the sentence.
2. Added a missing case, `names-only`, to prove finding 1. This needed a new `names` argument in `list-and-upload.cs`, a `namesOnly` parameter on its `List` function, and a line in its header comment. The existing cases are unchanged and still pass.
3. Claims with no case were removed or narrowed: a dot file is "never served" (now: left out of the listing); the store's `ListAsync` needs no `ListDirectories`; a `PUT` sends `STOR`; the comparison with `curl -T` to a URL ending in a slash (now: write the file's name in the path); the `550 No such directory` reply text (now: the listing is refused).
4. Rubric 7: the Discussion did not say why the three refusals are the default or which setting loosens each. Added, with the limit on `AllowAnonymous`.
5. The missing-folder upload named no exception code in the prose. Added `RemoteAccessDenied`, `9`.
6. URL was not spelled out on first use. Done.
7. "The name is the last word" holds only for names without spaces. Said so. The `rfc959` citation moved from the Unix `ls -l` style, which that document does not define, to the long listing.
8. "The `-l` of the console recipe" leaned on another recipe. Removed with finding 1.
