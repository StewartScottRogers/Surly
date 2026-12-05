<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-watch-a-resource-change-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, observe.cs and verified.yml; after the fixes, lint, verify (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100, windows: 5 of 5 cases pass) and build were run again. No case was added or changed.
## Findings
All are minor and fixed by this reviewer.
1. Rubric 4 and 5: "`surl` notifies at once only for a change made over CoAP" was wider than the cases, which try one HTTP `PUT`. Fixed: the sentence now speaks of that `PUT` alone.
2. Rubric 4 and 8: the Discussion stated that the change reaches the observer when Max-Age runs out, which no case here tests. Fixed: it now says this test does not wait that long and points to the console recipe, citing RFC 7252 for what Max-Age means.
3. Rubric 4: "Either way the file is unchanged" had no case; neither refusal case reads the file afterwards. Fixed: removed.
4. Rubric 5: "has no way to stay registered" was an absolute. Fixed: `Curl.Api` offers no option to register as an observer (none found in the 0.4.0-preview.8 documentation or assembly names).
5. Rubric 7: the refusals did not say why writes are off by default. Fixed: one sentence added.
6. Rubric 9: HTTP, URL, UDP and RFC were not spelled out. Fixed.
7. "as the server expects" for the acknowledgement was not tested. Fixed: "as CoAP asks". The end of the observation after `DELETE` now cites RFC 7641.
8. observe.cs: the usage comment named `program.cs`. Fixed: `observe.cs`.
