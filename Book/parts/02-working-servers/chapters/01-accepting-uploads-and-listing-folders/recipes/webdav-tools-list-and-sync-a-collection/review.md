<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-list-and-sync-a-collection

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run. The stand-in cases need `python3` on PATH; here it was a copy of python.exe in a temporary environment.

1. "Carries on with the rest" was unproven: `/escape/` held only the bad entry. The stand-in now lists `kept.txt` too, and the case checks it is copied.
2. Added case `server-time-is-kept`.
3. Removed claims with no case: login/proxy/TLS, temporary-file rename, nothing uploaded, Windows names, first failure ends the run, nothing sent or contacted.
4. Added how to stop the stand-in.

## Earlier review

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `recipe.yml` (17 cases), `recipe.adoc`, `verified.yml` (verified 2026-12-11, surl 0.1.18, curl 8.23.0, Windows, all 17 cases pass), Curl's ADR-1164 at v0.4.0-preview.17, and `lint.py` with `.rel/p33`. verify.py was not re-run: no case was changed or added.

1. **Item 14, fixed.** The `--webdav-sync mirror` paragraph ran to 64 words and held two ideas: what the sync does, and what it writes. Split it after "after the files"; the second paragraph now starts "The sync writes one line per file".
2. **Items 4 and 5, fixed.** Four Discussion claims had no case: the sync never uploads; a name Windows cannot hold is refused on every platform; the first failure ends a sync and leaves the downloaded files; and a non-HTTP URL fails without contacting the server. ADR-1164 states each one, so each sentence now cites `<<curl-adr-1164>>`. The sentence about the temporary name was already cited. No case was added, because the stand-in has no collection that mixes good files with a failing sub-collection. A later revision could add a `/mixed/` path to `dav-server.py` and a case for "first failure ends the sync, downloaded files stay".
3. **Item 7, fixed.** The paragraph on the escaping path said what `curl` refuses but not why. It now says the refusal stops a listing from making `curl` write outside the named folder, and that no option loosens it. The `curl-describes-the-feature` case shows the feature has only three options, and none of them loosens it.
4. **Item 13, not fixed (minor, for the author).** "Use a different tool if the folder must match the server exactly" names no tool and links nothing. If the book gets a recipe for a two-way or deleting sync, link it here. Otherwise, naming the kind of tool (a mirroring tool that deletes) would help the reader. The pointer to `<<http-accept-uploads>>` for sending files is right.
5. **Lint, not a fault of this recipe.** `lint.py` reports that `<<webdav-tools-list-and-sync-a-collection-in-csharp>>` and `<<…-from-an-agent>>` point at no recipe yet. Those are the planned C# and MCP siblings, and the site shows them as "to come". Nothing to change until they are written.

Checked and fine: the Solution solves the Problem as stated (item 1). The listing half of the Problem is answered by `--webdav-list` in the Discussion with its own cases. The title and first sentence would find this recipe (items 2, 11). No option is there only for the test (item 3). Every option is explained as used here: `--directory`, `--allow-anonymous`, `-s`, `-S`, `-v`, `--no-webdav-list` and `--extended-help` (item 6). The recipe reads alone (item 8). WebDAV, HTTP, XML, URL, TLS and GMT are spelled out on first use (item 9). There is no "simply", "just" or exclamation mark, and "never" and "every" each rest on a case or on ADR-1164 (item 10). The case ids and claims are specific enough to port from, including the exact listing lines, the order of the sync output and the exit codes 1, 2, 8 and 22 (item 12).
