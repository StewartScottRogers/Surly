<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-resume-a-ranged-download-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, as a fresh reviewer, with `.rel/p26` on the path (surl-mcp 0.1.16, curl-mcp 0.4.0.0): `verify.py` run again, 5 of 5 cases pass on windows (verified.yml lists windows only; linux is declared but not shown there).

1. Fixed (truth, 4): the Discussion said that without `close=graceful` the server would reset the connection, that a reset discards unread bytes, and that the count would vary. No case runs without `close=graceful`, so this was a guess. Replaced with the claim the cases do prove: with `close=graceful` every byte sent arrives, so the next range starts exactly after the bytes on disk.
2. Fixed (acronyms, 9): AWS was not spelled out; now "Amazon Web Services (AWS)". "Access key ID" is now "access key identifier".
3. Fixed (truth, 7): the 403 now says why, the signature does not match. No option loosens this, so none is named.
4. Fitness and Reader (1, 2, 3, 8, 10, 11): the Problem is the reader's and the Solution does what it states with options all used. Cross-references are pointers only; no banned words, no exclamation marks.
5. Machine (12): case ids and regex claims are specific (206, 1499xxx, exitCode 18, resume offset by backreference). Not a defect: the events case allows 1 to 5 cuts and matches them to the count the program saw, which is the right looseness since the cut count depends on timing of the 2,000,000-byte range.
6. Note, no change: the "agent should read get_events before blaming the client" sentence is advice, not a claim, and is left in. The macOS exclusion is explained in recipe.yml.
