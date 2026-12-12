<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: code-generation-turn-a-command-into-csharp-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with recipe.yml, recipe.adoc, program.cs and verified.yml read (verified 2026-12-11, Windows only, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19, all three cases pass), and the console twin's recipe.yml for its title and scope. I did not re-run verify.py.

1. Item 2, for the author. The title, "Turning a curl Command into C# or PowerShell in C#", promises PowerShell, but this recipe covers `--csharp` only, as its last paragraph says. The console twin does cover both, so the title was copied from it. A reader searching for PowerShell generation would land here wrongly. Would satisfy it: a title that names C# only. I did not change it: the title is shared by the index, the chapter and the editorial plan, so the author decides.
2. Item 7, for the author. The POST case says the server answers 401 because it has no account and no uploads allowed, but the Discussion does not say why that is the default, nor name the `SurlServerOptions` setting that would loosen it (`AllowUploads`, which other recipes use). Would satisfy it: a case that starts the server with uploads allowed and shows the POST succeeding, and a sentence resting on it. I did not add the case: the POST case exists to show a refusal carried through, and a second one is the author's call.
3. Item 4, for the author. Two claims have no case: that `SendAsync` writes the C# "before the transfer", and that it "validates the list as the command line does" (only the dash refusal supports the second, in part). Would satisfy it: reword to what the cases show (the file exists and runs after `SendAsync` returns; a dash is refused), or add a case.
4. Item 14, fixed by me (minor): the POST paragraph ran about 70 words and held two ideas (what the code carries and why the server refuses; what the matching answers show). I split it into two paragraphs, wording unchanged, no case touched.
5. Item 3, note only: the "setup note" about the .NET version points to the console twin and says no case tests it. That is honest; the claim is not made here.

Items 1, 5, 6, 8, 9, 10, 11, 12 and 13 raised nothing. The Solution is one `GET` and its two answers compared; every option used (`csharp`, `ExtensionOptions`, `CurlContent.FromBytes`, the `X-Trace` header) is explained; acronyms are spelled out (URL) or are product names; there are no exclamation marks, "simply" or "just"; the case ids and claims are specific enough to port; the console twin is named for a reader who wants only the file.
