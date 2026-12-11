<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dane-check-a-certificate-against-tlsa-records

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), `recipe.yml`, `recipe.adoc`, `verified.yml` (verified, all 8 cases pass, surl 0.1.18 and curl 8.23.0, Windows only, 2026-12-11; not re-run) and Curl's ADR-1156 at v0.4.0-preview.17 (`.rel/p33/src/Curl/Documentation/Planning/Decisions/`). `lint.py` passes after the fixes below.

## Fixed (minor, prose only; no case changed, no case added)

1. Item 9: DNSSEC was used in the Problem and DNS in the Solution before either was spelled out (the Discussion spelled them out later). The Problem now spells out "Domain Name System Security Extensions (DNSSEC)" and the Solution "Domain Name System (DNS)"; the Discussion's later expansions are shortened to the bare acronyms.
2. Item 4: "port `53` is the default" had no case and no citation. ADR-1156 says so; the sentence now cites `curl-adr-1156`, and says the IPv6 address may be bare or `[IPv6]:port`, as the ADR does.
3. Items 5 and 13: the Discussion said nothing about a zone that is not signed, so a reader could take this recipe's refusal to mean any unsigned record is refused. ADR-1156 says a delegation proved insecure lets the certificate stand on curl's own check. Added a paragraph, cited to the ADR: with an unsigned zone `--dane` adds no check, so it is the wrong tool until the zone is signed, and the refusal here comes from `surl`, which is not a recursive resolver, giving no usable answer at all.
4. Items 1 and 4: the Problem asks for a refusal of a certificate the records do not match. The Discussion now says, cited to ADR-1156, that a signed record that does not match is refused with exit 60, and that the book has run neither that case nor the accepting one.
5. Item 14: seven Discussion paragraphs ran past 60 words, the longest about 120. Each was split at an idea boundary with no change of wording; the longest is now 55 words.

## For the author (not fixed: they touch the cases or need a signed zone)

6. Item 1: the Problem is a reader with a signed zone. The only refusal proved is "no usable answer" from a resolver that cannot answer for the root. A signed record that matches, and one that does not, cannot be run on a local machine. The Discussion is honest about it, so this is no reason to send the recipe back. It stays the largest gap, and the task Log and Decisions-Inbox already carry it.
7. Item 5, case `solution`: the claim says curl refuses "printing nothing", but the case captures `2>&1` and expects the `curl: (60) DANE: ...` line. The prose rightly says "prints nothing of the file". The claim would be exact as "printing only the error". Not changed, because cases are not the reviewer's to edit.
8. Item 5, case `solution`: the Discussion says `-s -S` make the `curl: (60)` line "the whole output", but the pattern is anchored with `\A` and not at the end. Anchoring with `\z` would prove the claim.
9. Item 9: TLSA is never expanded. RFC 6698 gives it no expansion, so it is fair to leave, but the Discussion could say that it is the record type's name and not an acronym.
10. Item 13: there is no recipe for pinning a server key without DNS (for example `--pinnedpubkey`). When one exists, link it here as the choice for a reader whose zone is not signed.
