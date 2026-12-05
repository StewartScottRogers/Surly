# lldap/lldap:2026-09-22-alpine (pulled, no build)

LLDAP (Rust, "light LDAP" for user/group management): a third LDAP implementation for Part A with a fixed,
simple tree (`ou=people`, `ou=groups`). Simple binds, search, ldaps; no StartTLS. 97.7 MB.
Declares `VOLUME /data` (SQLite database): always remove with `docker rm -fv`.

Run (JWT secret and key seed are random per run; never write them down; `adminpass` is a throw-away test value,
min. 8 characters; `<dir>` holds a throw-away `cert.pem`/`key.pem`, see `docker/glauth/README.md`):

    docker run -d --name <id>-lldap -e LLDAP_JWT_SECRET=$(openssl rand -hex 16) -e LLDAP_KEY_SEED=$(openssl rand -hex 16) \
      -e LLDAP_LDAP_USER_PASS=adminpass -e LLDAP_LDAP_BASE_DN=dc=example,dc=com \
      -e LLDAP_LDAPS_OPTIONS__ENABLED=true -e LLDAP_LDAPS_OPTIONS__CERT_FILE=/tls/cert.pem \
      -e LLDAP_LDAPS_OPTIONS__KEY_FILE=/tls/key.pem -v <dir>:/tls:ro \
      -p 127.0.0.1:<P>:3890 -p 127.0.0.1:<P+1>:6360 -p 127.0.0.1:<P+2>:17170 lldap/lldap:2026-09-22-alpine

Ready in ~2 s. Port 17170 is the web UI / GraphQL API (to add users; not needed for the smoke).

Smoke (2026-12-02; A = `uid=admin,ou=people,dc=example,dc=com`):

    wsl: curl -sS -u "$A:adminpass" "ldap://127.0.0.1:<P>/ou=people,dc=example,dc=com?uid,mail?sub?(objectClass=person)" -> admin, 0
    wsl: curl -sS -u "$A:adminpass" "ldap://127.0.0.1:<P>/ou=groups,dc=example,dc=com?cn,member?one" -> 3 lldap_* groups, 0
    wsl: curl -sS -u "$A:bad" ...                               -> (67) Login denied
    wsl: curl -sS "ldap://127.0.0.1:<P>/dc=example,dc=com?cn"   -> (38) LDAP: cannot bind (anonymous refused)
    wsl: curl -sS -k -u "$A:adminpass" "ldaps://127.0.0.1:<P+1>/ou=people,dc=example,dc=com?uid?sub" -> admin, 0
    wsl: curl -sS -k --ssl-reqd -u "$A:adminpass" "ldap://127.0.0.1:<P>/..." -> (64) Requested SSL level failed (no StartTLS)
    git: curl -sS -u "$A:adminpass" "ldap://127.0.0.1:<P>/ou=people,dc=example,dc=com?uid?sub" -> admin, 0
    git: curl -sS -k -u "$A:adminpass" "ldaps://127.0.0.1:<P+1>/..." -> admin, 0
    git: curl -sS -u "$A:bad" ...                                -> (38) ldap_win_bind Unavailable

Gotchas:
- Anonymous binds are refused at bind time (38), where glauth refuses at search time (39) and OpenLDAP allows them.
- No StartTLS (WSL `--ssl-reqd` -> 64; glauth gives 1 for the same case).
- Read WSL curl's exit code inside WSL (`wsl -e sh -c '...; echo $?'`): `wsl.exe` turns exit code 67 into 127.

Re-confirmed 2026-12-04 (ports 39405/39406): WSL search admin 0, wrong password 67, ldaps 0; Git search 0.
