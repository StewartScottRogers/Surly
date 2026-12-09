<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks4a-let-the-proxy-resolve-the-name-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, reading recipe.yml, recipe.adoc, name.cs and verified.yml (status verified, 2026-12-09, windows only, all three cases pass); I did not re-run verify.py, and the cross-referenced recipe keys all exist.

1. Fixed (item 4, minor): the Discussion said "The same listener served this request too". Each case starts its own server, so no listener was shared. Reworded to "The same `socks4a://` listener serves a `socks4://` client too", which is what the `socks4-sends-an-address` case proves (a socks4a:// listen URL, a socks4:// proxy URL, status 200).
2. Observation, no change (items 4 and 6): the last Discussion paragraph says what `-x`, `-s`, `-S` and `--max-time` are behind, but no case proves `-s` and `-S`. They are the mapping the console recipe documents and are harmless, so I left them. If the author wants strictness, drop `-s` and `-S` from `curl-options`.
3. Observation, no change (item 7): the `00 5B` refusal is the proxy's honest answer to a name it cannot resolve, and no surl option loosens it, so there is no loosening option to name. The Discussion is right to say none.
4. Fitness, truth, reader and machine items (1 to 3, 5, 8 to 12) pass: the Solution answers the Problem as stated, every Discussion claim has a case, acronyms are spelled out on first use, the voice is plain, and the case ids and claims are specific enough to port from.
