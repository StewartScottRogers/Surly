<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: jsonrpc-call-a-method-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, and Book/AI.md. `verify.py jsonrpc-call-a-method-in-csharp` re-run on Windows with the pinned programs: verified, all four cases pass.

1. Item 9 (acronyms), fixed: the Problem used "JSON-RPC" and the title uses "HTTP" with neither spelled out, and the JSON expansion sat in the Discussion. The Problem now spells out JSON-RPC and HTTP, and the Discussion no longer repeats the JSON expansion.
2. Item 14 (paragraph length), fixed: three Discussion paragraphs ran past 60 words (the calls and notation paragraph, the `Surl.Api` paragraph, and the `HttpListener` one inside it). Each is split in two with no change of wording.
3. Item 4 (claims with cases), fixed by citation: "the feature has no URL scheme" has no case. It now cites <<curl-adr-1028>>. It stays a citation, not a tested claim.
4. Item 4, left: "`Surl.Api` has no JSON-RPC server and no way to answer a `POST` with a body" rests on the Surl bug report named in `recipe.yml`, not on a case. The recipe states it as the reason for the stand-in, which is honest, so it stays. Re-check at the next Surl re-pin.
5. Item 7, left: the refusal of invalid params says what happens but not why that is the default or what would loosen it. No loosening option is known and no case exists, so nothing can be added.
6. Items 1, 2, 3, 5, 6, 8, 10, 11, 12, 13: no findings. The Solution does what the Problem asks. The only option used, `jsonrpc`, is explained as it works here. Cases are specific enough to port. The recipe names the console and agent recipes and the hand-posted route for caller-chosen ids. The voice is plain.
