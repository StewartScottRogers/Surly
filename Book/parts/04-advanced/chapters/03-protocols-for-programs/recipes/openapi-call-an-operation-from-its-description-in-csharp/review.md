<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: openapi-call-an-operation-from-its-description-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs (the FromOpenApi calls) and verified.yml (all seven cases pass on Windows, Surly.Curl.Api 0.4.0-preview.20). I did not re-run verify.py.

1. Fitness (items 1 to 3): the Problem and Solution match. The solution case builds and sends one operation, and the other cases cover each claim. No option exists only to pass the test. Nothing to change.
2. Fixed, item 9: "URL" was never spelled out. It now reads "server Uniform Resource Locator (URL)" at first use in the Discussion. "API" and "JSON" were already spelled out.
3. Fixed, item 14: four Discussion paragraphs ran past 60 words. I split them, with no change of wording except where item 4 below says so: the `FromOpenApi` / `CurlClient.SendAsync` paragraph, the "In the solution" paragraph, the refusals paragraph, and the stand-in paragraph.
4. Fixed, item 7: the Discussion named the refusals but not why the relative server URL is refused or what loosens it. I added one paragraph restating the `relative-server` case: `/v1` names no host, and passing a server URL, as the solution does, is the way past it. No new claim; it restates the case.
5. Open, item 4 (author's call, no fix made): two Discussion statements have no case here. They are "`ExtensionOptions` refuses `--openapi`" and "`Surl.Api` has no OpenAPI server and no way to answer with a body of its own". Both come from the recipe.yml comments, ADR-1630 and the Surl bug report, not from a case. I did not add a case because `program.cs` would have to change. Either add a case that sets `--openapi` through `ExtensionOptions` and expects the refusal, or soften both sentences to cite `<<curl-adr-1630>>` and the bug report. The second sentence is scope, not a result, so it is lower risk.
6. Observation, item 5: verified.yml lists only Windows. The Discussion makes no platform claim, so no change is needed. The status stays unreconciled until the other two platforms have run.
7. Observation, item 12: case ids are clear. `other-methods` covers DELETE only; a port would read it as "method follows the operation's verb". The claim text says so, so I left it.
8. Items 8, 10, 11, 13: pass. The recipe reads alone, the voice is dry with no "simply" or "just" and no exclamation marks. The one-sentence Problem names `Curl.Api`, OpenAPI 3 and the stand-in, which is enough for an index lookup. It points to the console and agent recipes for the nearby problems.
