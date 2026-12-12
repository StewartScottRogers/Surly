<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-receive-a-dictionary-compressed-response-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (all eight cases `pass`, Windows only, 2026-12-11, Surly.Curl.Api 0.4.0-preview.19, Surly.Surl.Api 0.1.18). I did not re-run verify.py.

Fixes I made, all in recipe.adoc (no case changed):

1. Item 4. "differs from version 1 by one character" was wrong: program.cs replaces "version 1" and "version = 1", two characters. Now "two characters".
2. Item 4. Removed "The property can only be set in an object initializer": no case shows it.
3. Item 4. Removed "The folder outlives the client, so any later request that names it is served from the same store": the cases use one client, so none proves it. The `what-curl-sent` case does show the stored copy being offered again.
4. Item 5. Removed "A real server compresses each response itself, and still only for a client that named a dictionary it knows": no case or citation.
5. Item 4. Removed "The cause is a server that compressed against a dictionary the client did not offer": a guess about servers; the `wrong-dictionary` case proves only the code.
6. Item 14. Split four Discussion paragraphs that ran over about 60 words or held two ideas: the options paragraph, the request-headers paragraph, the `dcb`/`dcz` paragraph, and the `DictionarySite` paragraph.

Findings left for the author:

7. Item 5. "This works the same on Linux, macOS and Windows." The header of recipe.yml and verified.yml agree that only Windows has run. The sentence is the template's. Either run verify on the other two platforms or change it to say what was run.
8. Item 9. `dcb` and `dcz` appear in the paragraph on request headers before the next paragraph says what they are. Spell them out at first use ("`dcb`, dictionary-compressed Brotli").
9. Item 3. `ExtensionOptions` and `CurlClient.Create()` are the plain route, and no option is there only for the test. The `?coding=` query on `DictionarySite` exists only to drive cases, and the Discussion says so. No change needed.

Checked and fine: items 1, 2 (the title and Problem match what a search would use), 6, 7 (the wrong-hash refusal is explained and the code named), 8, 10, 11, 12 (case claims carry the byte counts, header values and hashes), 13 (the last paragraph says when not to use it).
