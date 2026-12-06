<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-spot-a-truncated-recording
Verdict: accept with fixes
Checked against Book/REVIEW.md, by a fresh run reading recipe.yml, recipe.adoc, check-recording.cs and verified.yml, and re-running `verify.py surl-spot-a-truncated-recording` on the newest pin (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11, .NET 11.0.100, Windows): verified, 4 of 4 cases pass.

## Findings

1. Fixed (minor): the Discussion used `HTTP/1.1` without spelling out HTTP (item 9). It now reads "(Hypertext Transfer Protocol, version 1.1)" at first use. No case touched.
2. Fitness (items 1 to 3): the Problem is the reader's, and title plus first sentence would be found by a search for dropped or cut-short recordings. The Solution is the simplest the API offers: three public members, no option used only to pass the test.
3. Truth, not blocking: the `solution` claim says the four dropped exchanges are the oldest, but the stdout proves only the counts (5 kept, 4 dropped) and that exchange 9 is truncated. Which five survive is not printed. A later revision could add a case that prints the kept ExchangeIds (expected 5 to 9). I did not add it; the recipe is accurate as far as the counts go.
4. Truth, not blocking: the defaults 1000 exchanges, 1 MiB per exchange and 10000 events are stated in the Discussion and in the `roomy` claim, but no case reads them back; `roomy` shows only that nine fetches fit. They are the program's documented defaults, not a guess, but a case printing `new SurlServerOptions().MaxRecordedExchanges` and the other two would prove them.
5. Truth, not blocking: "byte for byte" and "it is not a `surl` option" are cited to the Surl README but not proven by a case.
6. Item 7: the Discussion says the recording is bounded but not why (memory held by a long run), nor that raising the three limits is the loosening. The Solution line of the program says "raise the limits", so the loosening is implied; one sentence on why the default is bounded would satisfy it.
7. Reader (items 8 to 10): readable alone; the two See Also entries are pointers. Voice is plain, no exclamation marks, no "simply" or "just". The Discussion never says what exit 0 and exit 1 mean for the program; the cases show 0 for a whole record and 1 for a partial or absent one, and a sentence would help.
8. Machine (items 11 and 12): case ids (`solution`, `roomy`, `events-dropped`, `not-recording`) and claims are specific enough to port. `events-dropped` rightly claims only "above 0" and uses a regex.
