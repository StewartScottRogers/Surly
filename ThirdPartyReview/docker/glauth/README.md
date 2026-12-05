# glauth/glauth:v2.5.5 (pulled, no build)

GLAuth v2.5.5: a small Go LDAP server whose users live in a TOML file. A second LDAP implementation (not OpenLDAP)
for Part A: simple binds, search scopes, per-user search capabilities (→ "Insufficient access"), ldaps.
101 MB. The image has `sh` but no coreutils (`cat`, `ls`, `head` missing): use `docker cp` to inspect it.

`config.cfg`: glauth's own sample (`/app/docker/default-config-standalone.cfg`) trimmed, ldaps enabled,
`LimitFailedBinds = false` (the sample blocks a source for 60 s after 3 wrong binds). Published sample passwords:
`hackers` / `johndoe` = `dogood`, `serviceuser` = `mysecret`. `serviceuser` may search everything; `hackers` only
`ou=superheros`. Base DN `dc=glauth,dc=com`.

TLS: make a throw-away pair before the run (never commit it), e.g.

    docker run --rm -v <dir>:/tls alpine:3.24.4 sh -c 'apk add -q --no-cache openssl && openssl req -x509 \
      -newkey rsa:2048 -nodes -days 30 -subj /CN=localhost -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" \
      -keyout /tls/key.pem -out /tls/cert.pem && chmod 644 /tls/*.pem'

Run:

    docker run -d --name <id>-glauth -v <repo>/docker/glauth/config.cfg:/app/config/config.cfg:ro \
      -v <dir>:/app/tls:ro -p 127.0.0.1:<P>:3893 -p 127.0.0.1:<P+1>:3894 glauth/glauth:v2.5.5

Smoke (2026-12-02; B = `cn=serviceuser,ou=svcaccts,dc=glauth,dc=com`):

    wsl: curl -sS -u "$B:mysecret" "ldap://127.0.0.1:<P>/dc=glauth,dc=com?cn,mail?sub?(objectClass=posixAccount)" -> 3 users, 0
    wsl: curl -sS -u "$B:bad" ...                               -> (67) Login denied
    wsl: curl -sS "ldap://127.0.0.1:<P>/dc=glauth,dc=com?cn"    -> (39) search failed Insufficient access (anonymous)
    wsl: curl -sS -u "cn=hackers,ou=superheros,dc=glauth,dc=com:dogood" ".../ou=superheros,dc=glauth,dc=com?cn?sub" -> 2 entries
    wsl: curl -sS -k -u "$B:mysecret" "ldaps://127.0.0.1:<P+1>/dc=glauth,dc=com?mail?sub?(cn=johndoe)" -> mail, 0
    wsl: curl -sS -k --ssl-reqd -u "$B:mysecret" "ldap://127.0.0.1:<P>/..."  -> (1) Unsupported protocol (no StartTLS)
    git: curl -sS -u "$B:mysecret" "ldap://127.0.0.1:<P>/dc=glauth,dc=com?mail?sub?(cn=johndoe)" -> mail, 0
    git: curl -sS -k -u "$B:mysecret" "ldaps://127.0.0.1:<P+1>/..."  -> mail, 0
    git: curl -sS -u "$B:bad" ...                                -> (38) ldap_win_bind Inappropriate Authentication

Gotchas:
- No StartTLS: use ldaps (or OpenLDAP 2.6 / OpenDJ for StartTLS).
- Anonymous search is refused (39), unlike OpenLDAP.
- Entries appear twice in subtree results under different DNs (`cn=johndoe,ou=superheros,dc=...` and
  `cn=johndoe,ou=superheros,ou=users,dc=...`): glauth's virtual tree, not a client bug.
- Read WSL curl's exit code inside WSL (`wsl -e sh -c '...; echo $?'`): `wsl.exe` turns exit code 67 into 127.

Re-confirmed 2026-12-04 (ports 39400/39401): WSL subtree search 3 users, wrong password 67, anonymous 39, ldaps mail; Git ldap search 0, wrong password 38.
