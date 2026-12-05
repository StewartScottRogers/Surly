# dovecot/dovecot:2.4.5 (Dovecot 2.4 config syntax)

`zz-curlreview.conf` adds `pop3` to `protocols`, sets `auth_allow_cleartext = yes` (2.4 name of 2.3's
`disable_plaintext_auth = no`) and PLAIN/LOGIN. Any user name; password from env `USER_PASSWORD` (static passdb in the image).
Container ports: 31143 imap, 31993 imaps, 31110 pop3, 31995 pop3s (self-signed cert built in), 31587 submission.
Mail lives in an anonymous volume at /srv/vmail (empty on each new container).

```
docker run -d --name <id>-dovecot -p 127.0.0.1:<imap>:31143 -p 127.0.0.1:<imaps>:31993 \
  -p 127.0.0.1:<pop3>:31110 -p 127.0.0.1:<pop3s>:31995 -e USER_PASSWORD=pass \
  -v <this dir>/zz-curlreview.conf:/etc/dovecot/conf.d/zz-curlreview.conf:ro dovecot/dovecot:2.4.5
```

Smoke:

```
curl -u alice:pass -T msg.eml imap://127.0.0.1:<imap>/INBOX
curl -u alice:pass imap://127.0.0.1:<imap>/
curl -u alice:pass pop3://127.0.0.1:<pop3>/
curl -k -u alice:pass imaps://127.0.0.1:<imaps>/
```

## OAuth (optional)

Also mount `zz-oauth2-keycloak.conf` as `/etc/dovecot/conf.d/zz-oauth2-keycloak.conf`, and run both on one docker network
with Keycloak: `quay.io/keycloak/keycloak:26.8.2 start-dev --import-realm --hostname http://keycloak:8080`, network alias
`keycloak`, `keycloak/curlreview-realm.json` (unmodified copy of the repo realm) mounted at `/opt/keycloak/data/import`.

```
TOKEN=$(curl -s http://127.0.0.1:<kc>/realms/curlreview/protocol/openid-connect/token \
  -d grant_type=password -d client_id=curl-device -d username=alice -d password=alice -d scope=openid | jq -r .access_token)
curl -u alice --oauth2-bearer "$TOKEN" imap://127.0.0.1:<imap>/                            # OAUTHBEARER
curl -u alice --login-options AUTH=XOAUTH2 --oauth2-bearer "$TOKEN" imap://127.0.0.1:<imap>/
```

Dovecot validates through the Keycloak userinfo endpoint (`introspection_mode = auth`), because Keycloak 26.8
answers RFC 7662 introspection with `active:false` ("Client 'curl-confidential' is not in the token audience") and
the realm has no audience mapper. Tokens must carry scope `openid`. Tampered token or wrong `-u` user: exit 67.
