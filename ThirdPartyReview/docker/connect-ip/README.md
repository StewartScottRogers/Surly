# curlreview/connect-ip:1

MASQUE CONNECT-IP (RFC 9484) from `quic-go/connect-ip-go` v0.8.0 (`792d120`), the project's own `integration/`
proxy, server and client in one image. Builder `golang:1.26.11-alpine3.24` (v0.8.0 needs Go 1.26), runtime
`debian:trixie-slim` with iproute2, iptables, ethtool, ping, tcpdump (upstream uses `ubuntu:24.04`). For the port's
`--masque` CONNECT-IP mode.

- `ROLE=proxy`: the upstream `proxy/run.sh` (drops plain forwarding between its two interfaces, so traffic can only
  pass through the tunnel), then the proxy on udp/443, template `https://proxy:443/vpn`. Assigns `ASSIGN_ADDR` to the
  client and advertises route `ROUTE`; `FILTER_IP_PROTOCOL` (0 = all, 6 = TCP only) restricts what may be proxied.
- `ROLE=server`: HTTP on 80, HTTP/3 on 443, reachable only via the proxy (`GATEWAY`).
- `ROLE=client`: the upstream test client, `TESTCASE=ping | http | http3 | filtertcp | filetransfer`.
- Every role needs `--cap-add NET_ADMIN`; proxy and client also need `--device /dev/net/tun`.
- TLS: each proxy/server start makes a throw-away Ed25519 self-signed cert (as the upstream Makefile does). The test
  client skips verification. No keys are in the image.

Build: `docker build -t curlreview/connect-ip:1 .`

## Smoke: the project's own integration tests

`docker-compose.yml` here is the upstream compose file reduced to IPv4, with one image and prefixable names
(`${PREFIX}-proxy`, `-client`, `-server`). Proxy udp/443 is also published on `127.0.0.1:${PROXY_HOST_PORT:-39610}`.

```
cd docker/connect-ip
for t in ping http http3 filetransfer; do
  PREFIX=h4 TESTCASE=$t docker compose -p h4-cip up --exit-code-from client
  PREFIX=h4 docker compose -p h4-cip rm -fsv
done
PREFIX=h4 FILTER_IP_PROTOCOL=6 TESTCASE=filtertcp docker compose -p h4-cip up --exit-code-from client
PREFIX=h4 docker compose -p h4-cip down -v      # also removes the h4-cip_* networks
```

Result (2026-12-02), all exit 0:
`ping test: transmitted 50, received 50`; `HTTP test: got body "Hello, World!\n"`; http3 passes;
`HTTP test: got 1048576 bytes` (filetransfer); filtertcp: the client drops the UDP packet locally
(`destination address / protocol not allowed: 194.166.100.3 (protocol: 17)`) as expected.

## Gotchas and limits

- The upstream `run.sh` files are not executable after the clone: the entrypoint runs them with `bash`.
- Subnets are fixed (194.166.0.0/24 client side, 194.166.100.0/24 server side, as upstream). Two copies cannot run at
  once; pick another subnet pair in a copy of the compose file if needed.
- Client and proxy are the same stack (quic-go + connect-ip-go). No other CONNECT-IP client was available.
- For the port on the host: the proxy's template authority is `proxy:443`, the cert is self-signed `CN=proxy`, and
  the server network is only reachable through the tunnel (target 194.166.100.3). The host-published port was not
  exercised by a host-side client.
- IPv6 test cases (`pingv6` etc. upstream) are not included.
