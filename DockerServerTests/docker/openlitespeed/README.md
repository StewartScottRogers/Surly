# litespeedtech/openlitespeed:1.9.4-lsphp82 (HTTP/3 via lsquic)

Pulled image
`litespeedtech/openlitespeed@sha256:65b65949828b8799b6079facc861acbe5cd9198040cde05f6df2739e2df49cde`.
OpenLiteSpeed 1.9.4 with **lsquic 4.11.1**: an HTTP/3 server that is neither nghttp3 nor quiche, plus HTTP/1.1 and h2
on TCP. `quicEnable 1` is on by default; responses carry `alt-svc: h3=":443"; ma=2592000, h3-29=":443"`.

| Container port | What |
|---|---|
| 8088 | plain HTTP, `Example` vhost |
| 443/tcp + 443/udp | HTTPS (h2, h1) and HTTP/3, vhost `localhost` (docroot `/var/www/vhosts/localhost/html`) |
| 7080 | WebAdmin console (not used) |

The certificate is the image's built-in self-signed `webadmin.crt` (`CN=buildkitsandbox`, no SAN): use `-k`.

## Run

```
docker network create <id>-h3
docker run -d --name <id>-ols --network <id>-h3 --network-alias ols -p 127.0.0.1:<P>:8088 -p 127.0.0.1:<P+1>:443 \
  -p 127.0.0.1:<P+1>:443/udp litespeedtech/openlitespeed:1.9.4-lsphp82
docker exec <id>-ols sh -c 'cd /var/www/vhosts/localhost/html && echo "hello from openlitespeed" > hello.txt &&
  head -c 300000 /dev/urandom > big.bin && sha256sum big.bin'
docker run --rm --network <id>-h3 --entrypoint sh i81b4u/byo-curl:8.23.0-2026120101 -c 'curl -sk --http3-only https://ols/hello.txt'
```

Clean up with `docker rm -fv <id>-ols; docker network rm <id>-h3`.

## Smoke results (2026-12-04, ports 39120-39121, network `m1-h3`)

| Client | Command | Result |
|---|---|---|
| curl-fedora 8.21 | `-sk --http3-only https://ols/hello.txt -w '%{http_version} %{http_code}'` | `3 200` |
| curl-fedora 8.21 | `-sk --http3-only https://ols/big.bin` | SHA-256 matches the file |
| curl-fedora 8.21 | `-sk -I https://ols/hello.txt` | `alt-svc: h3=":443"; ma=2592000, h3-29=":443"; ma=2592000` |
| debian-curl 8.24.0-rc2 (OpenSSL and GnuTLS) | `--http3-only` | `3 200` (see `docker/debian-curl`) |
| byo-curl 8.23 | `-sk --http3-only --tls-earlydata --rate 1/m URL URL` | both 200; second transfer `SSL reusing session with ALPN 'h3'` (ticket resumption over QUIC) |
| WSL curl 8.18 | `-sk https://127.0.0.1:39121/hello.txt` | HTTP/2 200; `/nope` 404 |
| WSL curl 8.18 | `http://127.0.0.1:39120/` | 200 |

## Gotchas

- **0-RTT is not proven**: curl resumed the session but logged no early-data line, and neither container curl
  supports `--ssl-sessions` to carry a ticket between runs. Within one run a second URL reuses the QUIC connection;
  `--rate 1/m` forces a new connection after the idle timeout. Check 0-RTT with a packet capture before relying on it.
- Run HTTP/3 clients on the Docker network; QUIC through Docker Desktop's UDP port forwarding was not tested.
- The certificate has no SAN, so no client can verify it without `-k`; for verification tests use nghttp2/openssl-tls.
