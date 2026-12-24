<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# privacy-pass facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl (Curl 1aacee858f, v0.4.0-preview.31), 2026-12-24, Windows.

- The token request is a POST with no login: without `--allow-anonymous` it is 401 and curl exits 67, on a server with no account too. curl sends neither `-u` nor a login in the issuer's URL to the issuer. The guarded path stays guarded.
- Issuer and origin apart: `--privacy-pass-key issuer.key` on one, `--privacy-pass-token-key issuer.pem` (`openssl rsa -pubout`) on the other. Keys that do not match: curl exit 8, `The PrivateToken challenge's token-key is not one the issuer directory lists.` (only when `--privacy-pass` names the origin of the issuer).
- A path ending in `/` covers what is beneath it. In Git Bash set `MSYS_NO_PATHCONV=1`, or surl exits 2 on the rewritten path.
- Store `privacy_pass`: `mint_token` (`path`, `host`) answers `authorization`; `list_spent` answers `count`. Events kind `privacy_pass`: `challenge_sent`, `token_issued`, `token_accepted`.
- `--privacy-pass-type 1`: curl gets and spends a type 1 token when `--privacy-pass` is the request URL, though its help says type 2 only. Given the issuer's origin it exits 8 (Curl BL-7080, fixed after this pin). With both types it takes type 2.
