# openidentityplatform/opendj:5.2.0

OpenDJ 5.2.0 (pulled, `openidentityplatform/opendj@sha256:111f7270355c0163eff2d5d578d99b2ee026cf7134752ecc37b80e865a91904b`,
611 MB, CDDL). Second LDAP server with LDAPS, StartTLS, referrals, paged results and SASL. ~40 s to bootstrap.

`data/curl.ldif` is loaded by the image's bootstrap (mounted at `/opt/opendj/bootstrap/data`):
`ou=test` with `uid=alice` (`alicepw`, `description: hello from opendj`) and `uid=bob` (`bobpw`), and the referral
entry `ou=elsewhere,dc=example,dc=com` (`ref: ldap://ldap.elsewhere.test:389/ou=people,dc=elsewhere,dc=test`).
`SAMPLE_DATA=250` adds `ou=People` with `user.0` .. `user.249` (a search large enough for paging / size limits).
Root: `cn=Directory Manager` / `password`. The LDAPS/StartTLS certificate is self-signed, generated at bootstrap.

Run (Git Bash):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-opendj -e ROOT_PASSWORD=password -e ADD_BASE_ENTRY=--addBaseEntry \
      -e SAMPLE_DATA=250 -v "$(cygpath -w <this folder>/data):/opt/opendj/bootstrap/data:ro" \
      -p 127.0.0.1:<P>:1389 -p 127.0.0.1:<Q>:1636 openidentityplatform/opendj:5.2.0
    # ready when the log shows "The Directory Server has started successfully" after "Loading ... curl.ldif"

Smoke (2026-12-02):

    wsl curl -sS "ldap://127.0.0.1:<P>/dc=example,dc=com?cn,mail,description?sub?(uid=alice)"  -> DN + cn, mail, description
    wsl curl -sSk "ldaps://127.0.0.1:<Q>/uid=alice,ou=test,dc=example,dc=com?description?base"   -> hello from opendj
    wsl curl -sS --ssl-reqd -k "ldap://127.0.0.1:<P>/uid=alice,...?uid?base"   -> works; access log shows StartTLS result=0
    wsl curl -sS "ldap://127.0.0.1:<P>/ou=People,dc=example,dc=com?uid?one" | grep -c '^DN:'  -> 250
    wsl curl -sS "ldap://127.0.0.1:<P>/ou=elsewhere,dc=example,dc=com??base"
        -> (39) LDAP remote: search failed Referral A referral entry ... must be processed at a different server
    wsl curl -sS "ldap://127.0.0.1:<P>/dc=example,dc=com?ou?one"  -> ou=People and ou=test; the referral is silently skipped
    wsl curl -u "uid=alice,ou=test,dc=example,dc=com:bad" ...       -> (67) Login denied
    Git for Windows: curl -sS -u "uid=alice,ou=test,dc=example,dc=com:alicepw" "ldap://..." and -k "ldaps://..." -> same entries
    Git for Windows referral base search -> (39) LDAP remote: Referral

Gotchas:
- **Git for Windows curl (WinLDAP) without `-u` fails**: `(38) LDAP local: bind via ldap_win_bind Invalid Credentials`.
  With no user WinLDAP tries a Negotiate bind with the Windows logon (it only reads `supportedSASLMechanisms`).
  Use `-u ":"` for an anonymous simple bind, or a DN and password.
- Git for Windows curl cannot do StartTLS: `--ssl-reqd` on `ldap://` gives `(4) LDAP local: explicit TLS not supported`.
- The log's `SYNC ... ldap.elsewhere.test could not be resolved` errors come from the referral entry and are harmless.
- Neither reference curl sends the paged-results control; the 250-entry search checks large result handling only.
- Server logs: `/opt/opendj/data/logs/access` inside the container shows each bind, search and extended operation.
