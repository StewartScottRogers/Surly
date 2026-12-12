<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: diagnostic-log-write-curls-own-log-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all 8 cases pass, Windows only, Surly.Surl.Api 0.1.18, Surly.Curl.Api 0.4.0-preview.20, which matches build/packages.yml). I did not re-run verify.py.

1. Fitness (1 to 3): the Solution does what the Problem asks. Create the client with `LogLevel` and `LogFile`, dispose it, read the file. Nothing in it is there only to make a test pass. Fine.
2. Fixed (item 14): four Discussion paragraphs ran past about 60 words or held two ideas: the server and 404 paragraph, and the failing-transfer paragraph. I split them at sentence boundaries. No words changed.
3. Open (item 4): "`CurlRequest.Debug` is something else, the `-v` trace of the conversation" has no case here, and the closing "use `CurlRequest.Debug`" advice rests on it. Add a case that sets `Debug` and shows its output differs from the log, or cite the console recipe or a bibliography key. Not changed, because it needs a new case or source.
4. Open (item 4): "The file is created when `CurlClient.Create` is called" has no case. The cases show the file exists after disposal, not when it appears. Drop the creation claim or add a case that checks the file before disposal.
5. Open (item 4): "They write the same lines in the same format" as the command line has no case in this recipe. Cite the console recipe, or say only what the cases show: lines of the form time stamp, level, part, message.
6. Open (item 4): "The client logs nothing" for an unopenable `LogFile` is not shown. The case checks only the fetch result and `LogFileOpenFailed`. Say "the fetch still succeeds" and leave the rest out.
7. Open (item 4): "`CurlLogLevel` has `None`, `Error`, `Warning`, `Info` and `Verbose`, each including the ones before it". Each level has a case, but only Verbose-includes-Info and Error-excludes-Warning are shown. Soften it, or add a case that shows Warning includes Error, which the `warning` case already does.
8. Open (item 4): "no `Debug`" is claimed, but the specification keeps the proof in a comment in recipe.yml, which is not a case. The Discussion says "there is no case that asks for it", which is accurate and honest, but a claim should have a case. Either add a case that expects a compile or runtime refusal, or cite the console recipe.
9. Note (item 13): the "wrong choice" paragraph names `CurlRequest.Debug` and the dead-server recipe, with a link. It is enough. See finding 3 for the unproven support.
10. Note (items 9 and 10): no unspelled acronyms in prose beyond identifiers. Voice is dry, with no exclamation marks and no "simply" or "just". "That is enough at a terminal and no use to a test that wants the file" is opinion, but harmless and backed by the `to-standard-error` case.
11. Note (item 12): case ids and claims are specific enough for a port. The expected stdout lines are exact, and that is the strength of this recipe.
12. Note (item 7): the recipe refuses nothing by default, so item 7 does not apply.

Minor fixes made: finding 2 only. No case was changed or added.
