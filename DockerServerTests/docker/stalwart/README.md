# stalwartlabs/stalwart:v1.2.0

Stalwart 1.x keeps its configuration in a JMAP registry, not TOML. `config.json` only names the data store.
Provision once in recovery mode, then restart normally. Data lives in a named volume.

```
docker run -d --name <id>-stalwart -p 127.0.0.1:<mgmt>:8080 \
  -v <this dir>/config.json:/etc/stalwart/config.json:ro -v <id>-stalwart-data:/var/lib/stalwart \
  -e STALWART_RECOVERY_MODE=1 -e STALWART_RECOVERY_ADMIN=admin:adminpass stalwartlabs/stalwart:v1.2.0
curl -u admin:adminpass -H 'Content-Type: application/json' --data-binary @setup.json http://127.0.0.1:<mgmt>/jmap/
docker rm -f <id>-stalwart
docker run -d --name <id>-stalwart -p 127.0.0.1:<https>:443 -p 127.0.0.1:<imaps>:993 -p 127.0.0.1:<imap>:143 \
  -p 127.0.0.1:<smtps>:465 -p 127.0.0.1:<sub>:587 -p 127.0.0.1:<pop3>:110 -p 127.0.0.1:<pop3s>:995 \
  -v <this dir>/config.json:/etc/stalwart/config.json:ro -v <id>-stalwart-data:/var/lib/stalwart stalwartlabs/stalwart:v1.2.0
```

`setup.json` creates domain `test.local`, user `alice@test.local` / `Curl-Review-Pass-2026` (weak passwords are refused),
and cleartext listeners 143/110/587 (default listeners are only 25, 443, 465, 993, 995, 4190, 8080).
TLS is self-signed (`-k`). On 143/110/587 AUTH needs STARTTLS first (`--ssl-reqd`); plain AUTH there gives exit 67.

Smoke:

```
curl -k -u alice@test.local:Curl-Review-Pass-2026 imaps://127.0.0.1:<imaps>/
curl -k -u alice@test.local:Curl-Review-Pass-2026 --mail-from alice@test.local --mail-rcpt alice@test.local -T m.eml smtps://127.0.0.1:<smtps>
TOKEN=$(./get-token.sh https://127.0.0.1:<https>)
curl -k -u alice@test.local --oauth2-bearer "$TOKEN" imaps://127.0.0.1:<imaps>/                   # OAUTHBEARER
curl -k -u alice@test.local --login-options AUTH=XOAUTH2 --oauth2-bearer "$TOKEN" imaps://127.0.0.1:<imaps>/
```

`get-token.sh` gets a token without a browser: dynamic client registration (`/auth/register`), then the login page's
JSON calls (`POST /api/auth` with `authCode`, then `authConsent`), then PKCE code exchange at `/auth/token`.
Tokens last 3600 s. The image downloads its web UI from github.com when it starts.
