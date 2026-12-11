<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-fetch-through-a-wireguard-tunnel-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), reading `recipe.yml`, `recipe.adoc`, `verified.yml` (status `verified`, all five cases pass on Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, 2026-12-11) and `through-the-tunnel.cs`. Lint reports nothing for this recipe after the fixes. Verify was not re-run: the fixes touch prose only, no case.

1. Item 2 and 11 (fixed). The title promises "without Admin Rights" but the Problem did not say it, so a search or an index reader could not match on it. Added "and no administrator rights" to the Problem.
2. Item 9 (fixed). "URL" in the Solution was not spelled out. It now reads "Uniform Resource Locator (URL)".
3. Item 5 (fixed). "fails with exit `7` before any packet is sent" claimed more than the case proves: `nothing-leaves-the-tunnel` checks the exit code and the message, not the absence of packets. Removed "before any packet is sent".
4. Item 14 (fixed). Four Discussion paragraphs ran past 60 words (66, 69, 63 and 65). Each was split at its sentence boundary into two, with no word changed: the `start_server` paragraph before "It stops that peer", the WireGuard paragraph before "The usual way onto", the names paragraph before "Curl's design", and the stranger paragraph before "A timeout through". The longest is now 56 words.
5. Items 1, 3, 4, 6, 7, 8, 10, 12, 13: no finding. The Solution case fetches through the tunnel with 200 and shows the `Host` the server saw; every option used (`--wireguard`, `-s`, `-S`, `-w`, `--connect-timeout`) is explained as it acts here; each refusal (exit 7, 6, 28 and `PathRefused`) has a case and a reason, and the stranger case names the option that bounds the wait; the DNS-through-the-tunnel part is honestly marked unproved; the last Discussion paragraph says when not to use the recipe and links the alternative. No case was added or changed.
