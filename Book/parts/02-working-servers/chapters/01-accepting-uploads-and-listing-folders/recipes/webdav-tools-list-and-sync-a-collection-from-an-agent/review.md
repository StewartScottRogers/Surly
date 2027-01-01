<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-list-and-sync-a-collection-from-an-agent

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run. The stand-in cases need `python3` on PATH; here it was a copy of python.exe in a temporary environment.

1. Same `/escape/` change: the case now shows `kept.txt` downloaded beside the refusal.
2. Removed "or uploads" and "as it checks `-o`" (no case).

## Earlier review

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14), Book/AI.md, recipe.yml (13 cases), recipe.adoc, webdav.cs and verified.yml (verified 2026-12-11, all 13 cases pass, Windows only; curl-mcp 0.4.0.0, surl-mcp 0.1.18). verify.py was not re-run: no case or program changed, only prose. lint.py was run after the fixes.

1. Item 5, fixed. The Discussion said each downloaded file "gets the server's last-modified time as its own". No case proves that: `second-sync-is-current` would also pass if the copy kept the download time, since that is newer too. Replaced with "The next sync judges each file by its length and its last-modified time", which `changed-file-is-replaced` (length) and `older-file-is-replaced` (time) prove.
2. Item 5, fixed. "an XML body naming the properties it wants": `the-request` shows only the `Content-Type: application/xml` header, not the body. Cut "naming the properties it wants".
3. Item 14, fixed. Three paragraphs ran past 60 words (88, 73 and 85). Each was split at its second idea: the `PROPFIND` request and the listing format; the two edit outcomes and the advice to work on a second copy; exit code 22 and exit code 8.
4. Item 10, fixed. The `surl` paragraph opened "That is what happens against `surl`.", which pointed back at the `transfer` paragraph and read as a non sequitur. Now "Against `surl` the listing fails."
5. Item 7, fixed. The `PathRefused` refusal said what happens but not what would allow it. Added "The root is the limit: a folder inside `CURL_MCP_ROOT` is accepted.", a restatement of the refusal message and the `solution` case, which syncs into `mirror` inside the root.
6. Item 7, not fixed. The `refused` line for an entry that climbs out of the collection gives no reason why that is the default, and does not say whether any option loosens it. One sentence from <<curl-adr-1164>> would cover it, such as "a server could otherwise write anywhere on the agent's disk". Left for the author: it needs the ADR checked.
7. Item 5, noted. "The words after `refused:` in the second are the XML reader's own." `garbled-207-is-8` matches any text there (`[^\n]+`), so it proves there are words, not whose. Harmless, but a stricter pattern would back it.
8. Lint, noted. See Also links <<webdav-tools-list-and-sync-a-collection-in-csharp>>, which is not written yet. The site shows it as to come; the link resolves once the C# twin lands.

The rest stands. The Problem is the reader's and searchable (items 2, 11). The solution is one sync plus a check with `transfer`; `-s`, `-S` and `-v` each earn their place (items 1, 3, 6). Every acronym is spelled out on first use (item 9). The case ids and claims are specific enough to port (item 12). The recipe names when to go elsewhere: uploads, the `surl` folder listing, and the console and C# twins (item 13). No case was added or changed.
