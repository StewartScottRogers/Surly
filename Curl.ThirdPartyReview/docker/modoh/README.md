# modoh-server (ODoH relay and target)

Pulled image, pinned by digest: `jqtype/modoh-server:latest-slim` =
`jqtype/modoh-server@sha256:42bad512196c4ed21b1d622e225ccd8bc3cbb73a8b3dedbb48e178d2fbf7d2bd`
(`modoh-server 0.3.3`, source revision `59628880`, built 2026-02-14, MIT). Oblivious DNS over HTTPS (RFC 9230)
relay ("oblivious proxy") and target. For the port's `--odoh-proxy` / `--odoh-target` options.

Files here:

- `target.toml`, `relay.toml`: one role each, mounted at `/etc/modoh-server.toml`. Plain HTTP on 8080, no token
  validation, no source/destination access control (test only).
- `Caddyfile`: TLS front end (`caddy:2.11.9-alpine`) for both, as `odoh-target.test` and `odoh-relay.test`.
  Needed because a relay always forwards to `https://<targethost><targetpath>`.
- `Corefile`: `coredns/coredns:1.15.0` as the target's upstream; any `A` query under `example.test` answers
  `192.0.2.53`.
- `Dockerfile.odoh-client`: builds `curlreview/odoh-client:1` from `cloudflare/odoh-client-go` (`8d45d05`, the last
  commit, 2021-08-10; vendored `odoh-go` v1.0.0 = RFC 9230) on `golang:1.26.11-alpine3.24`, as an independent client.
- Test certs: `../masque-udp/mkcerts.sh` makes a throw-away CA and leaf certs. Never commit them.

## Smoke (Git Bash, `export MSYS_NO_PATHCONV=1`)

```
I=jqtype/modoh-server@sha256:42bad512196c4ed21b1d622e225ccd8bc3cbb73a8b3dedbb48e178d2fbf7d2bd
S=<scratch dir>; D=<this dir>; mkdir -p $S/certs
docker build -f $D/Dockerfile.odoh-client -t curlreview/odoh-client:1 $D
docker run --rm -v "$S:/w" -v "$D/../masque-udp/mkcerts.sh:/mkcerts.sh:ro" curlreview/masque-udp:1 sh /mkcerts.sh /w/certs odoh-target.test odoh-relay.test
# the relay must trust the test CA: system bundle + ca.pem
cat $S/certs/ca.pem > $S/certs/bundle.pem; docker run --rm --entrypoint cat $I /etc/ssl/certs/ca-certificates.crt >> $S/certs/bundle.pem
docker network create --subnet 10.239.4.0/24 h4-odoh
docker run -d --name h4-odoh-dns --network h4-odoh --ip 10.239.4.53 -v "$D/Corefile:/Corefile:ro" coredns/coredns:1.15.0 -conf /Corefile
docker run -d --name h4-odoh-target --network h4-odoh --network-alias odoh-target-app -p 127.0.0.1:39640:8080 \
  -v "$D/target.toml:/etc/modoh-server.toml:ro" $I
docker run -d --name h4-odoh-relay --network h4-odoh --network-alias odoh-relay-app -p 127.0.0.1:39641:8080 \
  -v "$D/relay.toml:/etc/modoh-server.toml:ro" -v "$S/certs/bundle.pem:/etc/ssl/certs/ca-certificates.crt:ro" $I
docker run -d --name h4-odoh-tls --network h4-odoh --network-alias odoh-target.test --network-alias odoh-relay.test \
  -p 127.0.0.1:39642:443 -v "$S/certs:/certs:ro" -v "$D/Caddyfile:/etc/caddy/Caddyfile:ro" caddy:2.11.9-alpine

docker run --rm --network h4-odoh -v "$S/certs:/certs:ro" -e SSL_CERT_FILE=/certs/ca.pem curlreview/odoh-client:1 \
  odohconfig-fetch --target odoh-target.test --pretty
docker run --rm --network h4-odoh -v "$S/certs:/certs:ro" -e SSL_CERT_FILE=/certs/ca.pem curlreview/odoh-client:1 \
  odoh --domain www.example.test --dnstype A --target odoh-target.test --proxy odoh-relay.test

unset MSYS_NO_PATHCONV; C="/c/Program Files/Git/ucrt64/bin/curl.exe"
"$C" -sS -D - -H "Host: odoh-target.test" -o configs.bin http://127.0.0.1:39640/.well-known/odohconfigs
"$C" -sS --ssl-no-revoke --cacert $S/certs/ca.pem --resolve odoh-target.test:39642:127.0.0.1 -o /dev/null \
  -w "%{http_code} %{content_type} %{size_download}\n" https://odoh-target.test:39642/.well-known/odohconfigs
```

Result (2026-12-02):

- `odohconfig-fetch`: `Config 1: Version(0x0001), KEM(0x0020), KDF(0x0001), AEAD(0x0001) KeyID(6f52...)`
  (RFC 9230: X25519, HKDF-SHA256, AES-128-GCM). The key is new on every start.
- `odoh` through the relay: `ANSWER SECTION: www.example.test. 60 IN A 192.0.2.53`, with EDNS padding.
- Reference curl, target direct: `200`, `content-type: application/octet-stream`, 46 bytes starting `002c 0001 0028`;
  via TLS: `200 application/octet-stream 46`.
- Reference curl, error paths: `POST /proxy` with no `targethost`/`targetpath` -> `400`; relay -> target with a
  garbage body -> `502`; wrong `Host` (`127.0.0.1:39640`) -> `421`.

Clean-up: `docker rm -fv h4-odoh-dns h4-odoh-target h4-odoh-relay h4-odoh-tls; docker network rm h4-odoh`.

## Gotchas and limits

- `hostname` in the config must equal the `Host` header that arrives (Caddy passes the client's), else `421`.
- `upstream` must be an `IP:port`. A name fails at start with `Invalid configuration: invalid socket address syntax`,
  hence the fixed-IP CoreDNS and subnet.
- The relay trusts only `SSL_CERT_FILE` (`/etc/ssl/certs/ca-certificates.crt`): mount a bundle with the test CA there.
- The relay logs an OpenTelemetry `BatchSpanProcessor.ExportError` now and then (no collector). Harmless.
- `/.well-known/odohconfigs` is served as `application/octet-stream`.
- For the port on the host: target `https://odoh-target.test:39642/dns-query` and relay
  `https://odoh-relay.test:39642/proxy`, with `--resolve` to 127.0.0.1 and the test CA. The relay always forwards
  to port 443 of `targethost` unless the port is in `targethost`; inside the network that is Caddy.
- `odoh-client-go` is unmaintained (2021) but speaks the final RFC 9230 format, as shown above.
