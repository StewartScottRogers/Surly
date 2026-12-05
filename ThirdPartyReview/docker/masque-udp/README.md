# curlreview/masque-udp:1

MASQUE CONNECT-UDP proxy (RFC 9298 over HTTP/3) from `quic-go/masque-go` v0.6.0 (`c1cf0e4`, `cmd/proxy`), built on
`golang:1.26.11-alpine3.24` (v0.6.0's `go.mod` needs Go 1.26, so the planned 1.25 builder does not work), runtime `alpine:3.24.4`.
The image also has the project's own client, `masque-client` (`cmd/client`), which speaks HTTP/3 to a target through
the proxy. For the port's `--masque` option.

- Port: 4433/udp. Map it with `-p 127.0.0.1:<PORT>:4433/udp`.
- `TEMPLATE` env: the RFC 9298 URI template. Default `https://localhost:4433/masque?h={target_host}&p={target_port}`.
  The handler is mounted on the template's path, and the client's template must match it.
- Certificate: `/certs/cert.pem` + `/certs/key.pem` if mounted, else a fresh self-signed P-256 cert each start
  (SAN localhost, masque.test.local, 127.0.0.1; `docker logs` prints its SHA-256). No keys are in the image.
- `masque-client` has no "insecure" flag. Trust a test CA with `-e SSL_CERT_FILE=/certs/ca.pem`.
- Any command other than `proxy` runs instead of the proxy, e.g. `masque-client ...`.

Build: `docker build -t curlreview/masque-udp:1 .`

## Smoke (Git Bash, `export MSYS_NO_PATHCONV=1`)

The target is Caddy (`caddy:2.11.9-alpine`, HTTP/3 on udp/443), so the round trip is a full QUIC connection carried
in CONNECT-UDP datagrams.

```
C=<scratch dir>; mkdir -p $C/certs $C/proxy
docker run --rm -v "$C:/w" -v "<this dir>/mkcerts.sh:/mkcerts.sh:ro" curlreview/masque-udp:1 sh /mkcerts.sh /w/certs masque-proxy masque-target
cp $C/certs/masque-proxy.pem $C/proxy/cert.pem; cp $C/certs/masque-proxy.key $C/proxy/key.pem
docker network create h4-masque
docker run -d --name h4-mq-target --network h4-masque --network-alias masque-target \
  -v "$C/certs:/certs:ro" -v "<this dir>/Caddyfile.target:/etc/caddy/Caddyfile:ro" caddy:2.11.9-alpine
docker run -d --name h4-mq-proxy --network h4-masque --network-alias masque-proxy -p 127.0.0.1:39600:4433/udp \
  -v "$C/proxy:/certs:ro" -e 'TEMPLATE=https://masque-proxy:4433/masque?h={target_host}&p={target_port}' curlreview/masque-udp:1
docker run --rm --network h4-masque -v "$C/certs:/certs:ro" -e SSL_CERT_FILE=/certs/ca.pem curlreview/masque-udp:1 \
  masque-client -t 'https://masque-proxy:4433/masque?h={target_host}&p={target_port}' https://masque-target:443/hello
```

Result (2026-12-02): `dialed connection: [::]:39512 <-> 172.18.0.2:443`, `HTTP status: 200`,
`hello over HTTP/3 via CONNECT-UDP HTTP/3.0`.

Clean-up: `docker rm -fv h4-mq-target h4-mq-proxy; docker network rm h4-masque`.

## Gotchas and limits

- No reference client: Git for Windows curl and WSL curl have no HTTP/3, and C curl has no MASQUE. The only client
  checked is masque-go's own (the same QUIC stack, quic-go, as the proxy).
- The host-published UDP port works: a client container that reached the proxy as
  `--add-host masque-proxy:host-gateway` with template `https://masque-proxy:39600/...` (proxy `TEMPLATE` set to the
  same authority) got the same 200.
- masque-client resolves the target name itself and sends the proxy an IP (`h=<ip>`), so the client needs DNS for the
  target (`--add-host masque-target:<target IP on the network>` when it is not on the network).
- For the port on the host, use a template whose authority is `127.0.0.1:<PORT>` (or `localhost:<PORT>`) and a cert
  with that SAN (the default self-signed cert has both).
- The target need not be HTTP/3: any UDP service works (the proxy just relays datagrams), but then masque-client
  cannot be the client.
