<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: https-tell-certificate-failures-apart

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `recipe.yml`, `recipe.adoc`, `verified.yml`, the generated solution and claims blocks, and the leaf-only case of `https-serve-a-certificate-chain`. After the changes, `verify.py` (pins `.rel/p36`, Windows only) reported `verified` with every case passing, and `lint.py` reported 0 findings. Linux and macOS were not run, including for the added case.

1. **Added a case, `curl-shows-it` (item 3).** `curl -k -w "%{certs}"` prints the server's certificate, and `openssl x509` reads the issuer and end date from it with no `s_client`. The Discussion now says so. The Solution keeps `s_client`: the existing cases were not changed, and `%{certs}` on Windows printed no list of names when probed with a self-signed certificate.
2. **Fixed: "every command here carries it" was false (item 5).** The `-k` commands and the `revocation-on-windows` command do not carry `--ssl-no-revoke`. It now says "the checked fetches here".
3. **Fixed: a general claim with no case (items 4 and 5).** "A private authority publishes no list of revoked certificates" now speaks of this private authority only.
4. **Fixed: a claim with no case (item 4).** Removed "the number can differ there between platforms".
5. **Fixed: the issuer line read as proof (item 5).** The text now says the issuer is only a name, which anyone can write.
6. **Fixed: options not explained (item 6).** Added `-noout`, `-text` and `grep -E`. Reworded `-servername` and `-w`.
7. **Fixed: acronyms (item 9).** Spelled out Domain Name System and Internet Protocol.
8. **Fixed: long paragraphs (item 14).** Split the Discussion so that each paragraph is under 60 words.

Not fixed, outside this recipe: the generated Solution block says "then `curl` prints what it got" above output that `openssl` printed. That wording comes from `build.py`, so it is a mechanic's task.
