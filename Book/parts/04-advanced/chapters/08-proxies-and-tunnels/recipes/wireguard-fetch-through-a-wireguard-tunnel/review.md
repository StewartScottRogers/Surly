<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-fetch-through-a-wireguard-tunnel

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run. The stand-in cases need `python3` on PATH; here it was a copy of python.exe in a temporary environment.

1. Cut an unproven statement about what `curl` does off Windows when nothing listens.
2. Item 14: split two paragraphs. Added how to stop `surl`.

## Earlier review

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with recipe.yml, recipe.adoc and verified.yml. I re-ran `python3 build/verify.py wireguard-fetch-through-a-wireguard-tunnel` on Windows with pins p33 (surl 0.1.18, curl 0.4.0-preview.17): verified, 12 of 12 cases pass. `lint.py` reports 0 findings.

1. **Item 4, missing case (added).** The Discussion says `--wireguard` is refused together with `--unix-socket`, but only the `--vm-socket` pairing had a case. I added the case `one-connection-option-unix-socket` (exit 2, stderr `curl: the options --wireguard and --unix-socket each supply the connection a transfer runs over; give only one of them`) and added `--unix-socket` to `curl-options`. It passes. I did not change any existing case.
2. **Item 14, paragraph length (fixed).** Four Discussion paragraphs were over 60 words. I split each at its second idea:
   - the user-space tunnel / `--extended-help`;
   - `[Interface]` / `[Peer]`;
   - cryptokey routing / this recipe's peer;
   - no system resolver / the `DNS` line.

   The wording is unchanged, except "The one in this recipe" became "The peer in this recipe" so the new paragraph can be read on its own.
3. **Item 9, acronyms (fixed).** IP, inside "TCP/IP", was not spelled out. It now reads "TCP and Internet Protocol (TCP/IP) stack". HTTP, in "plain-HTTP `surl`", was not spelled out either. That phrase is now "a `surl` speaking plain Hypertext Transfer Protocol (HTTP)".
4. **Item 2, the reader's words (fixed).** The Problem named the answer, `--wireguard`, and a reader with this problem does not yet know that option. It now reads "fetch through it with the wg-quick file the team gave you". The title and the rest of the sentence are unchanged.
5. **Item 5, note (no change).** Two claims say slightly more than their cases observe, but neither needs a change:
   - `nothing-leaves-the-tunnel` claims a refusal "before any packet is sent". The case proves exit 7 and the `AllowedIPs` message with no peer running, but it does not watch the wire. The claim follows from the message and from the citation <<curl-adr-1159>>.
   - "encrypted twice" in the Transport Layer Security (TLS) paragraph is a direct consequence of `tls-runs-inside-the-tunnel`, not a separate claim.
6. **Coverage, note.** verified.yml lists only Windows so far. `no-peer-at-the-endpoint` is declared Windows-only, and both the recipe.yml comment and the Discussion explain why. The other platforms are for the verifier's next run.

Items 1, 3, 6, 7, 8, 10, 11, 12 and 13 pass:
- The Solution is the simplest one.
- Every option is explained as it is used here.
- The refusals give their reasons.
- The "wrong recipe" paragraph names the `wg-quick` interface case and points to the proxy recipes.
- The voice is plain, with no exclamation marks, "simply" or "just".
- The case ids and claims are specific enough to port from.
