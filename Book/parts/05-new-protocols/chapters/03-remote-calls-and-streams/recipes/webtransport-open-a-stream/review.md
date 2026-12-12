<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webtransport-open-a-stream
Verdict: accept with fixes
Checked against `Book/REVIEW.md` items 1 to 14, the recipe's `recipe.yml` (14 cases) and `verified.yml` (status verified, surl 0.1.18, curl 8.23.0, 2026-12-11, 14 of 14 pass; platform list is windows only). I read the files and did not re-run verify.py.

## Findings

1. Fixed (item 14): the Discussion had five paragraphs of 85 to 190 words. I split them, one idea each, with no change of wording except as listed in 2 and 3.
2. Fixed (items 4 and 5): three claims had no case. "`surl` accepts one on any path, `/echo` being only a name" is now "here to the path `/echo`" (every case uses `/echo`). "Echoes back each stream and datagram the session carries" is now "echoes back the stream or datagram it receives" (cases cover one of each). "And closes the session" is removed from the `curl` sentence (no case shows it).
3. Fixed (item 13): the recipe never said when not to use it. I added a closing paragraph: for ordinary HTTP/3 requests, which `surl` answers `405` here (case `other-requests-405`), use `https-serve-http3`.
4. Open, for the author (items 4 and 5): `nothing-listening` claims exit 7 "the same on Windows, Linux and macOS", but `verified.yml` lists windows only. An earlier review found exit 55 on Linux and macOS. Until a CI run passes on all three, the sentence is a guess on two platforms. `Book/build/verified.py` will show it.
5. Open (items 1 and 2): the Problem says "test a WebTransport client", but the Solution's client is `curl`. The reader who wants to test their own client is served by the `surl` half only. Consider "test a WebTransport server, or a client, ..." wording; I left the Problem alone as it is the index sentence.
6. Checked and fine: Solution answers the Problem and is the simplest form (the `plain`, `locked` and `open` servers are for the refusal claims, and the prose says the reader does not need them); every option used is explained for this recipe (item 6); the default refusals, 401 and exit 22, 60 and 58, name the loosening option or flag (item 7); acronyms are spelled out on first use (item 9); no exclamation marks, "simply" or "just" (item 10); case ids and claims are specific enough to port (item 12). The `ports 8081 to 8083` sentence matches the build's port mapping.
