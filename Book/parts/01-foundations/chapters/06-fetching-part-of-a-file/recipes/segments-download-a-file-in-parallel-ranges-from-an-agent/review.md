<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: segments-download-a-file-in-parallel-ranges-from-an-agent

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. Reworded a garbled sentence about exit codes 2 and 22.

## Earlier review

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14) and `Book/AI.md`, reading `recipe.yml`, `recipe.adoc`, `segments.cs`, `mcp.json` and `verified.yml` (all four cases `pass` on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18; verify.py was not re-run). `lint.py` reports one finding for this recipe, the link in finding 7. No case was changed and none was added.

1. Fixed (item 9). SHA-256 was used without being spelled out. The Solution sentence now reads "Secure Hash Algorithm 256 (SHA-256)".
2. Fixed (item 5). "The download itself works the same on a file of any size" had no case. It now says the download does not depend on the size and that this recipe tests only 40,000 bytes.
3. Fixed (item 5). "`curl-mcp` reports any nonzero exit as a tool error" generalised from two cases. It now names the two exits the cases show, `2` and `22`.
4. Fixed (item 5). "One that waits for `200` will never see it" now reads "will not see it here", which is what the `solution` case shows for `--segments 4`.
5. Fixed (item 13, accuracy). The when-not paragraph said four requests to a busy server were "three more than it needed". The `solution` case shows five requests (the `bytes=0-0` probe and four ranges), so it now says five requests are four more than needed.
6. Fixed (item 14). Six Discussion paragraphs ran from about 70 to 95 words. They are split at their idea boundaries, with no wording changed except the fixes above. Every Discussion paragraph is now 59 words or fewer.
7. Not fixed, for the author. See Also links `<<segments-download-a-file-in-parallel-ranges-in-csharp>>`, whose task (0447) is in `Factory/Tasks/Parked/`. The site shows it as "to come" and lint flags it. If the C# twin is not going to be written, drop the line.
8. Note (item 7). `curl`, not the server, refuses the count of 65. The Discussion says what is refused and how the agent sees it, but not why 64 is the limit or whether any option raises it. No case covers either, so nothing was added. The paragraph is acceptable as it stands.
9. Note (items 4 and 5). Two Discussion statements rest on outside sources, not cases: "`curl` may send two segments over one connection" (only the program's comment supports it) and the 64 KiB limit of `get_exchanges` (cited to `surl-readme`). Both explain why the file is small and make no claim about the result, so they stay.

Items 1 to 3, 6, 8, 10 to 12 pass. The Solution does what the Problem asks, the title and first sentence are the reader's search, and the program uses only the options the Discussion explains. `-s`, `-S` and `-w` are used for the agent's answer, not to make the test pass. The cross-references to the console recipe and to `http-download-in-parallel-segments-from-an-agent` are pointers, not prerequisites. AI, HTTP, MCP and SDK are spelled out on first use. The case ids and claims carry exact outputs that a port could implement from.
