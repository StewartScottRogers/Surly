# curlreview/openldap26:1

OpenLDAP 2.6.15 (Alpine 3.24.4 packages `openldap`, `openldap-back-mdb`, `openldap-clients`, all `2.6.15-r0`)
replacing `osixia/openldap:1.5.0` (OpenLDAP 2.4, end of life). Same suffix and admin DN as osixia, so old repros
keep working: `dc=example,dc=org`, `cn=admin,dc=example,dc=org` / `admin` (osixia's published default).
27.5 MB instead of 373 MB.

Content (`seed.ldif`, loaded with `slapadd` on first start): `ou=people`, `uid=alice` (password `alicepw`),
`uid=bob` (password `bobpw`), each with `cn`, `sn`, `mail`. ACL: anonymous read of everything except
`userPassword`; users can bind as themselves.

Listeners: `ldap://` on 389 (StartTLS offered, not required) and `ldaps://` on 636. A self-signed certificate and key
are made at every start (CN and SAN from `HOST`, plus `localhost` and `127.0.0.1`), never stored. To use a trusted
chain, mount `-v <dir>:/tls:ro` with `cert.pem` and `key.pem` (e.g. from `docker/gen-test-certs.sh`).

Env: `LDAP_ADMIN_PASSWORD` (default `admin`), `HOST` (default `localhost`), `DEBUG` (slapd `-d` level, default 0;
`256` logs every operation).

Build: `docker build -t curlreview/openldap26:1 .`

Run: `docker run -d --name <id>-openldap26 -p 127.0.0.1:<P>:389 -p 127.0.0.1:<P+1>:636 curlreview/openldap26:1`

Smoke (2026-12-02; WSL curl 8.18 / OpenLDAP 2.6.10 client, Git for Windows curl 8.22 / WinLDAP):

    wsl:  curl -sS "ldap://127.0.0.1:<P>/dc=example,dc=org?cn,mail?sub?(uid=alice)"     -> DN + cn + mail, exit 0
    wsl:  curl -sS -u "cn=admin,dc=example,dc=org:admin" "ldap://127.0.0.1:<P>/uid=bob,ou=people,dc=example,dc=org?mail" -> mail, 0
    wsl:  curl -sS -u "uid=alice,ou=people,dc=example,dc=org:alicepw" ".../uid=alice,...?uid"   -> uid, 0
    wsl:  curl -sS -u "cn=admin,dc=example,dc=org:bad" "ldap://127.0.0.1:<P>/dc=example,dc=org" -> (67) Login denied
    wsl:  curl -sS -k --ssl-reqd "ldap://127.0.0.1:<P>/uid=alice,ou=people,dc=example,dc=org?uid" -> StartTLS, uid, 0
    wsl:  curl -sS -k "ldaps://127.0.0.1:<P+1>/uid=alice,ou=people,dc=example,dc=org?uid"       -> uid, 0
    wsl:  same without -k                                                                    -> (60) self-signed
    git:  curl -sS -u "cn=admin,dc=example,dc=org:admin" "ldap://127.0.0.1:<P>/dc=example,dc=org?cn?sub?(uid=*)" -> 2 entries, 0
    git:  curl -sS -u ":" ".../uid=bob,ou=people,dc=example,dc=org?mail"                     -> mail, 0
    git:  curl -sS -k -u ":" "ldaps://127.0.0.1:<P+1>/uid=bob,ou=people,dc=example,dc=org?mail" -> mail, 0
    git:  curl -sS -u "cn=admin,dc=example,dc=org:bad" ...                                    -> (38) ldap_win_bind Protocol Error
    in container: ldapsearch -x -H ldap://localhost -ZZ -D cn=admin,dc=example,dc=org -w admin -b dc=example,dc=org "(uid=*)" uid
                  (with LDAPTLS_REQCERT=never) -> 2 entries; ldaps:// the same; wrong password -> Invalid credentials (49)

Gotchas:
- Git for Windows (WinLDAP) needs `-u DN:pw` or `-u ":"`, has no StartTLS, and reports a wrong password as
  exit 38 (Protocol Error), where WSL curl says 67.
- Read WSL curl's exit code inside WSL (`wsl -e sh -c '...; echo $?'`): `wsl.exe` turns a Linux exit code 67 into
  127 with "User not found. Error code: Wsl/WSL_E_USER_NOT_FOUND".
- The admin password is hashed with `slappasswd` at start; changing `LDAP_ADMIN_PASSWORD` on a restarted container
  works because `slapd.conf` is rewritten every start.
- No paged-results test: neither reference curl sends the control.

Re-confirmed 2026-12-04 (ports 39410/39411): WSL anonymous search 0, wrong admin password 67, `--ssl-reqd` StartTLS 0; Git `-k -u ":"` ldaps 0.
