<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-point-a-client-at-a-test-zone

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), with recipe.yml, recipe.adoc and verified.yml read; `verify.py dns-point-a-client-at-a-test-zone` re-run on .rel/p26 (surl 0.1.16, curl 8.23.0): verified, all seven cases pass.

1. Fixed (item 9): SOA, NS and A were used without being spelled out. Now "start of authority (SOA)", "name server (NS)" and "address (A) record".
2. Fixed (item 4): the Discussion said a `.test` name "cannot reach a real host by mistake". No case proves that; the `without-doh-url` case shows only that this machine's resolver does not know `api.example.test`. The sentence now says exactly that.
3. Fixed (items 4, 5): "and no call is made" for `old-api.example.test` was inferred; the case checks only exit 6 and the message. Now "has no address to call". The case claims `name-not-in-zone` and `untrusted-certificate` still say "no call"/"never made"; I did not change cases. Satisfied if the author rewords those claims, or adds a check that the server saw no request.
4. Fixed (item 5): "DoH is the way to give curl a resolver of your own" was a universal claim with no case. Now "how this recipe gives curl a resolver of its own".
5. Not a defect, for the author: `verified.yml` lists only `windows`. The recipe is `verified` but not yet run on Linux or macOS; the book's publishing rule wants all three.
6. Fitness (items 1 to 3): the Solution solves the stated Problem, and every option used (`--directory`, `--cert`, `--key`, `--dns-transport`, `--doh-url`, `--cacert`, `-s`, `-S`, `-o`, `-w`) is explained as used here. `--doh-insecure` and `--dns-servers` are in cases and explained as alternatives, not as part of the solution. The sentence on `/dns-query` and "TLS from the first byte" rests on the surl-readme citation and the solution case, which is acceptable.
7. Reader and machine (items 8, 10 to 12): the recipe reads alone, the voice is plain, there are no exclamation marks, "simply" or "just", the See Also targets exist, and the case ids are specific enough to port from.
