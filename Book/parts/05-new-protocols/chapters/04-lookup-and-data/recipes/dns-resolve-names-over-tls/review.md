<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-resolve-names-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md, Book/AI.md, recipe.yml, recipe.adoc and verified.yml (verified 2026-12-06 on Windows, surl 0.1.16, curl 8.23.0, all 8 cases pass). I did not re-run verify.py.

1. Fitness (1-3): the Solution is one `curl --dns-over-tls --cacert` call that resolves the name from the zone and fetches the file. It is the simplest route the two programs offer. Every option in recipe.yml (`--directory`, `--cert`, `--key`, `--dns-transport`, `-s`, `-S`, `--max-time`, `--cacert`, `--dns-over-tls`) is explained in the Discussion, and exit codes 0, 2, 6, 58 and 60 are all covered by cases.
2. Truth (4-7): every Discussion claim maps to a case. The exit-6 collapse (untrusted certificate and missing name give the same code) is shown by `name-not-in-zone` and `resolver-untrusted-certificate`. The refusals (58 with no certificate, 2 for TCP plus TLS on one port) give their reason and name the loosening option (`--self-signed`). The two-byte length framing is cited to the README and RFC 7858, not tested. The citation is acceptable, but a port could not take it from the cases alone.
3. Reader (8-10), fixed minor: "A record" was not spelled out on first use. It now reads "address (A) record". See Also used "DNS over HTTPS" with HTTPS unexpanded. It now spells out Hypertext Transfer Protocol Secure (HTTPS). Cross-references are pointers only, and all four targets exist. Voice is plain, with no exclamation marks, "simply" or "just".
4. Machine (11-12): the title and Problem are enough for an index lookup. Case ids and claims are specific. Nit, not required: no case proves that `--cacert` also leaves the later plain-HTTP fetch unaffected. It is irrelevant here because that fetch is plain HTTP.
5. Note: verified.yml lists only Windows. Linux and macOS verification is pending before the recipe is published on all three platforms.

No cases were changed or added.
