# ghcr.io/tls-attacker/tlsattacker (scripted malformed TLS servers)

Pulled image `ghcr.io/tls-attacker/tlsattacker@sha256:9452c5a94bb88bb18a452da926b81beba6aa5a3d215fed595b0ca947c841ff33`
(tag `latest`, about three years old: pin by digest). `TLS-Server.jar` plays one XML workflow trace per run: it
accepts **one** connection, runs the trace, and exits. The traces here are TLS 1.2 with RSA key exchange
(`TLS_RSA_WITH_AES_128_CBC_SHA`) and the tool's built-in self-signed certificate (`-k`).

| File | Server behaviour | Expected client result |
|---|---|---|
| `good-handshake.xml` | correct handshake, then reads application data and closes without answering | handshake done, GET sent, then exit 56 (no HTTP response) |
| `alert-after-hello.xml` | ServerHello then fatal alert `handshake_failure` (40) | exit 35 |
| `bad-cert-length.xml` | Certificate message with `certificatesListLength` + 1 | exit 35 |
| `bad-finished.xml` | server Finished `verify_data` with first byte XOR 0xFF | exit 35 |

## Run (one container per connection)

```
MSYS_NO_PATHCONV=1 docker run -d --name <id>-tlsa -p 127.0.0.1:<P>:4433 -v "$(pwd -W)/docker/tlsattacker:/wf:ro" \
  --entrypoint java ghcr.io/tls-attacker/tlsattacker@sha256:9452c5a94bb88bb18a452da926b81beba6aa5a3d215fed595b0ca947c841ff33 \
  -jar /apps/TLS-Server.jar -port 4433 -workflow_input /wf/bad-finished.xml
```

Wait ~6 s for the JVM, connect once, then `docker rm -fv <id>-tlsa` and start it again for the next client.
`docker logs` shows what the server received and sent.

## Smoke results (2026-12-04, port 39140)

| Trace | WSL curl 8.18 `-sSk --tls-max 1.2 --ciphers AES128-SHA:ECDHE-RSA-AES128-SHA` | Git for Windows 8.22 `-sSk --tls-max 1.2` |
|---|---|---|
| good-handshake | `SSL connection using TLSv1.2 / AES128-SHA`, GET sent, exit 56 `unexpected eof` | exit 56 `server closed abruptly (missing close_notify)`; log shows the full handshake |
| alert-after-hello | exit 35 | exit 35 `SEC_E_ILLEGAL_MESSAGE` |
| bad-cert-length | exit 35 | exit 35 `SEC_E_INVALID_TOKEN` |
| bad-finished | exit 35 | exit 35 `SEC_E_INVALID_TOKEN` |

## Gotchas

- OpenSSL curl must offer an ECDHE suite too (`--ciphers AES128-SHA:ECDHE-RSA-AES128-SHA`): the traces send an
  `ec_point_formats` extension, and with `--ciphers AES128-SHA` alone OpenSSL aborts with `unsolicited extension`
  (exit 35) before the scenario under test is reached. Schannel offers both by default.
- The server exits after one connection; a second request or a retry gets connection refused (exit 7).
- Only TLS 1.2 RSA traces are written; TLS 1.3 traces would need new XML.
