<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: zsync-fetch-only-the-changed-blocks-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `zsync.cs`, `mcp.json` and `verified.yml` (all four cases `pass`, curl-mcp 0.4.0.0, surl-mcp 0.1.18, Windows, 2026-12-11). Cases and program are unchanged; I did not re-run `verify.py` because only prose changed. `lint.py` reports one finding for this recipe, the dangling link noted in finding 6.

1. **Truth (items 4, 5), fixed.** The Discussion said `%{size_download}` reports "the bytes written rather than the bytes that crossed the network". The `solution` case contradicts that: there `-w` prints `16`, the range alone, not the 64 bytes written. Only the `up-to-date` case prints `64` with nothing fetched. I rewrote the paragraph to state both results the cases show (`64` with no request for `notes.txt`, `16` in the Solution) and kept the advice to read `get_exchanges`. For the author: `64` with no transfer may be a Curl fault in `%{size_download}` under `--zsync-seed`. That is the verifier's call, and I have not filed it.
2. **Reader (item 9), fixed.** "URL" was used without being spelled out. The first use now reads "Uniform Resource Locator (URL)".
3. **Truth (item 4), fixed.** "`-o` names the file to write, which must lie inside `CURL_MCP_ROOT`" was a rule with no case behind it, since no case writes outside the root. It now says the file is "here inside `CURL_MCP_ROOT`, the folder `curl-mcp` is confined to", which the `solution` case shows.
4. **Options (item 6), fixed.** `listen_urls` with port `0` and the `bound_urls` it returns were used but not explained. I added one sentence to the `start_server` paragraph.
5. **Truth (item 5), noted.** The error-path cases (`other-version`, `not-a-control-file`) stop before `get_exchanges`. So "after a last whole-file 200" and "before the server is asked" rest on the `-w` status (`200`, `000`) and on the citation of curl ADR-1349, not on what the server recorded. The citation covers it, and I added no case. If a future revision prints the server's record on the error paths, both claims become direct.
6. **Reader (item 8), noted.** See Also links `<<zsync-fetch-only-the-changed-blocks-in-csharp>>`, which is planned (`Factory/Tasks/Parked/0448`) but not written. The site shows it as a recipe to come. No change is needed.
7. **Refusals (item 7), not applicable.** `surl` refuses nothing here. The two failures are `curl`'s (exit 61, SHA-1 mismatch; exit 26, not a control file), and both are explained along with how the agent tells them apart.

Items 1, 2, 3, 10, 11, 12, 13 and 14 pass. The Solution does what the Problem asks, and `-w` earns its place because three claims read it. The voice is plain, with no "just", "simply" or exclamation marks. When not to use the recipe is stated, with links to the resume and byte-range recipes. Every Discussion paragraph is 60 words or fewer; the longest, about the control file deciding what is written, is 52.
