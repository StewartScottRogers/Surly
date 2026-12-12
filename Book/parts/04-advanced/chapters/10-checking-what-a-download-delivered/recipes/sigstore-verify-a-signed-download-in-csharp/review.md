<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sigstore-verify-a-signed-download-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml` (verified 2026-12-11, Windows only, six cases pass; I did not re-run it).

1. Fitness (1 to 3): the Solution is the request with four extension options plus a test class, which is what the Problem asks for. No option is there only to pass the test. Accepted.
2. Truth (4, 5): every refusal claim in the Discussion (codes 60, 2 and 26, the changed file) has a case here. Three claims have no case in this recipe: identity and issuer compared exactly with no pattern, `curl` not checking the inclusion proof, and no built-in root. The console sibling `sigstore-verify-a-signed-download` carries the exact-comparison case (`identity-is-not-a-pattern`). Fix made: the exact-comparison sentence now points to that recipe, and the inclusion-proof sentence cites `curl-adr-1101`. If the author wants this recipe self-proving, add cases for them; I did not.
3. Truth (4): the sentence that `CurlRequest.ExtensionOptions` is an ordered list has no case; it is a plain description of the type used in `program.cs`. Left as is.
4. Refusals (7): the Discussion names why code 60 is given but not that no option loosens the identity or issuer check (there is none in the cases). Left as is; the Solution has no loosening option to name.
5. Reader (9): "HTTP" was not spelled out. Fix made: spelled out on first use. "MSTest" and "SHA-256" are named in the text or spelled out; Fulcio is a proper name, explained as the Sigstore authority.
6. Length (14): two paragraphs ran past about 60 words (the options paragraph and the test-certificate paragraph). Fix made: each split in two, no words changed except those listed here.
7. Reader (8, 13): readable alone. It names the checksum recipe for when the publisher only prints a digest and links the console and agent siblings in See Also. Accepted.
8. Machine (11, 12): the case ids and claims name the exception, the code and the message text, which is enough for a port. Accepted.
9. Voice (10): no exclamation marks, "simply" or "just". Accepted.
10. Remaining for the author: `verified.yml` lists only Windows; the recipe is not passing on Linux and macOS until CI writes those.
