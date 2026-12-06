<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-check-a-pushed-image-manifest
Verdict: accept with fixes
Checked against REVIEW.md items 1 to 12, reading recipe.yml, recipe.adoc, check-manifest.cs and verified.yml (status verified 2026-12-05 on windows, Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11, 6 of 6 cases pass); verify.py was not re-run.

1. Fitness (1 to 3): the Problem is the reader's, and the Solution does exactly it: tag, manifest, each blob, by size and hash. No option exists only to pass the test. Accepted.
2. Minor fix, item 4: the Discussion said `Curl.Api` "logs in at the registry's token endpoint". No case shows a token endpoint. Replaced with the plain fact the solution case shows: the request carries the account in `Authentication`.
3. Minor fix, items 4 and 5: "The listener is TLS from the first byte" had no case. Reworded to "speaks TLS", which the solution case supports (the push works with the generated certificate trusted).
4. Minor fix, item 5: "hashes each blob before sending it" generalised from the one layer the `digest-checked` case pushes. Now "a blob".
5. Minor fix, item 9: "URL" was not spelled out; now Uniform Resource Locator on first use.
6. Not fixed, item 7 (needs a case): the Discussion says `AllowUploads` "lets it push" and gives the 400 refusal for an unknown layer, but there is no case for a push refused when `AllowUploads` is off, and the 400 refusal does not say why a registry refuses such a manifest by default. Adding either needs a new case in check-manifest.cs and a verify run; I did not add one. Satisfied by a case such as `uploads-off` and a sentence on it.
7. Item 8: readable alone; the See Also entries are pointers only. Item 10: voice is plain, no exclamation marks, "simply" or "just". Items 11 and 12: case ids and claims are specific, with exact digests, sizes and codes in the expected output.
