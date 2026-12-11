<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oblivious-doh-hide-lookups-from-the-resolver

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `recipe.yml` (18 cases), `recipe.adoc` and `verified.yml` (status verified, surl 0.1.18, curl 8.23.0, all 18 cases pass, Windows only). `lint.py` passes after the fixes below; its only notes on this recipe are the two See Also links to the C# and agent recipes not written yet, which the site shows as to come. No case was changed and none was added.

1. Fixed (item 9). The Problem used DNS and HTTPS before either was spelled out; DNS was spelled out only in the Solution and HTTPS late in the Discussion. The Problem now spells out Domain Name System (DNS) and Hypertext Transfer Protocol Secure (HTTPS), as the sibling DNS recipes do. The Solution's repeat, "the Domain Name System (DNS)", became "DNS".
2. Fixed (item 2). The Problem named `--odoh-proxy` and `--odoh-target`, which a reader with the problem does not know yet. It now says what ODoH is in the reader's terms: questions sealed for a target and relayed by a proxy. The Solution still names both options.
3. Fixed (item 9). "IPv6" is now spelled out as Internet Protocol version 6 (IPv6). "Over HTTPS (HTTP over Transport Layer Security)" now gives TLS as an acronym too, since the last paragraph and See Also use "TLS".
4. Fixed (item 14). Three Discussion paragraphs ran past 60 words with two ideas each. Each is now split in two: what the option pair replaces, then the two-URL and no-option cases; how the HTTPS target is checked, then `--cacert`, `-k` and the untrusted case; the refusals (exit 2), then what `-s`, `-S`, `--max-time` and `--extended-help` do.
5. Not fixed, for the verifier (item 5). `verified.yml` covers Windows only, and the `recipe.yml` header says so. The recipe stays in `new-protocols` until Linux and macOS runs pass, as `AI.md` requires before it moves forward.

Items checked with no finding:

- Fitness (1, 3): the Solution is the two options and the URL; the other options are explained and appear only in the cases that need them.
- Truth (4 to 7): every Discussion claim maps to a case. The configs request shows in `who-sees-what` ("target: configs to 127.0.0.1"), which backs "the target sees your address when it hands out the configs". "Never the name" is the proxy's log line in that case. The certificate refusal names both loosening options, `--cacert` and `-k`. "As long as different people run the two" is cited to `rfc9230`.
- Reader (8, 10): it reads alone; cross-references are pointers. The voice is dry; no exclamation marks, "simply" or "just".
- Machine (11, 12): case ids and claims say the exact exit code and the exact bracketed message, enough to port from. `surl-is-no-target` matches the message line ending with no bracket, so "no part named" is tested.
- When not to use (13): the last Discussion paragraph points to `encrypted-dns-look-up-names-over-tls-or-quic` and `dns-look-up-a-name`; See Also adds `ohttp-relay-send-a-request-through-oblivious-http`.
