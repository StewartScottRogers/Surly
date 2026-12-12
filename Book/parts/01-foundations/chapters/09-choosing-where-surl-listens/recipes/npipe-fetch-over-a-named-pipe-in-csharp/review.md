<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-fetch-over-a-named-pipe-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, through-a-pipe.cs and verified.yml (all six cases pass on Windows, dated 2026-12-11, newer than the last edit of recipe.yml; I did not re-run verify). `lint.py` reports nothing for this recipe, and every cross-reference and bibliography key resolves.

Minor fixes I made (all in recipe.adoc; no case changed, none added):

1. Item 9: "URL" and "HTTP" were used without being spelled out. The Solution now says "Uniform Resource Locator (URL) with the `http://` scheme", and the TLS paragraph says "plain Hypertext Transfer Protocol (HTTP)".
2. Item 14: four Discussion paragraphs ran past about 60 words. Split into one idea each: the `ExtensionOptions` and `npipe` paragraph, the `UnixSocketPath` and upstream curl paragraph, and the `SurlServer.StartAsync` and relay paragraph (three paragraphs now).
3. Item 5: removed "and the bytes go through it unchanged" and "Every connection of the transfer opens that pipe". No case shows byte-for-byte fidelity or that every connection uses the pipe. The sentence now reads "The transfer opens that pipe instead of a TCP connection", which the solution case proves.
4. Item 5: removed "Whoever answers on the pipe decides what those names mean". No case backs it.
5. Item 6: `SurlServerOptions.Files` is used in the program but was never mentioned. Added one sentence saying what it does here.

Findings left for the author (none blocks acceptance):

6. Item 4 and 5: "Upstream curl has no such option; this is one of the features the Curl port adds" has no case and no citation. If it stays, cite a source in the bibliography. If not, cut it. AI.md calls upstream curl a yardstick, not a subject.
7. Item 7: the bare-name refusal (`FailedInit`, exit 2) states what happens but not why that refusal is the default. Say why a name without `\\.\pipe\` is refused, only if curl-adr-1021 gives a reason. Otherwise leave it as a plain statement of the case.
8. Item 5: the exit numbers (7, 2, 35) appear in the claims but the cases assert only the `CurlException` code names. They are plain restatements of the mapping the claims make, so I left them. A later port that wants the numbers checked would need an assertion added.
9. Item 1: the Problem is a service that already listens on a pipe, and the Solution uses a relay because `Surl.Api` has no pipe listener. The Discussion says so plainly and says a real service needs no relay, so the Solution fits the Problem. Noted for the reader's sake only.

Items 1 to 3, 8, 10 to 13 pass: the Problem is in the reader's words and findable by title, the option shown is the simplest the two programs offer, the recipe reads alone, there are no exclamation marks, "simply" or "just", and it names the recipes to use for a Unix socket, a TCP port or the console.
