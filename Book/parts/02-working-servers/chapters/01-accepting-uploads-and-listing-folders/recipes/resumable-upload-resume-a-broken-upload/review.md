<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-resume-a-broken-upload

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml, and re-running `verify.py resumable-upload-resume-a-broken-upload` (result: verified; the Windows run passes every case, the Linux and macOS tus case is skipped here and still needs its own platform run).

Minor fixes made (recipe.adoc only; no case changed, none added):

1. Item 14: the paragraph on the `HEAD` recovery and the operating-system wording of the reset ran to about 90 words and held two ideas. Split it into two paragraphs.
2. Item 4: "a creation answered with a success but no `Location`" was wider than the case `no-location`, which proves `201 Created` only. Narrowed the sentence to `201 Created`.
3. Items 1, 2 and 11: the Problem said "your server", which a `surl` reader would take to mean `surl`, yet `surl` cannot do this (the recipe's own cases show it). The Problem now says "a server that accepts resumable uploads", so the index sentence tells a machine and a reader up front what the recipe needs.

Findings left for the author:

4. Item 4: the claim that over HTTP/2 or HTTP/3 a broken stream can end with 16, 18, 92 or 95 and be resumed has no case. It is cited to curl-adr-1398, which item 5 allows, but the Discussion should keep the citation and no one should read it as tested. A case would need an HTTP/2 stand-in; not worth it unless the author wants it.
5. Item 5: "a later one on the line wins over an earlier `--resumable-upload` in a script or a config file". The case proves only the command line. The config-file half is a guess; drop "or a config file" or add a case.
6. Item 4: the opening paragraph says a dropped plain `PUT` leaves "a fragment that no request can add to". The stand-in shows what the server kept, not that no server could accept it. Restate as what happened here, or cite.
7. Item 12: `tus-requests-linux-macos` and `tus-requests-windows` differ only in the reset wording. That is justified in the recipe.yml header and the Discussion; a Rust port should treat the wording as platform text and match on "Recv failure" and the offsets.
8. Item 13: when-not-to-use is present (a plain upload to `surl` points to http-accept-uploads, and a server without tus or the draft is warned off). It is the second-to-last Discussion paragraph; consider naming it in the Problem too, which fix 3 now begins to do.

Checked and fine: the Solution is the simplest form, `-T` with one added option (item 3). Every option used (`--resumable-upload`, `--no-resumable-upload`, `-T`, `-s`, `-S`, `-v`, `-w`, `--extended-help`, and the three `surl` options) appears in the Discussion with its role here (item 6). The `surl` refusals are explained (item 7). The acronyms HTTP, URL and IETF are spelled out on first use (item 9). The voice is plain, with no exclamation marks and no "simply" or "just" (item 10). The recipe reads alone, and its cross-references are pointers (item 8).
