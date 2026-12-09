<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ipfs-fetch-content-through-a-gateway-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md, by reading recipe.yml, recipe.adoc, program.cs and verified.yml (both cases pass, Windows only, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.15). verify.py was not re-run.

1. Fixed (rubric 4, 5): the Discussion said the refusal comes "before any request is sent". No case shows that; the case shows only the exception and its message. Removed the clause.
2. Fixed (4, 5): "the path a real gateway uses" is a claim about the outside world with no case or citation. Reworded to "the path shape the program builds".
3. Fixed (4, 5): "`Surl.Api` does not check that a file name is a content identifier" had no case. Replaced with what the program shows: the name is chosen for the test and the program does not check it. Also changed "Only the gateway is real" to "stand-in", since the gateway is the fake part.
4. Not changed (1, 2, 3): the Problem and Solution match. Both programs are used as the simplest route, and the second case covers the 404 claim.
5. Not changed (9): "API" is not spelled out, but it appears only inside the package names `Curl.Api` and `Surl.Api`, which are identifiers.
6. For the author (12): verified on Windows only; the other platforms are not recorded in verified.yml yet.
