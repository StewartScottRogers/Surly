# envoyproxy/envoy:v1.39.6 (CONNECT-UDP)

Envoy v1.39.6 (`envoyproxy/envoy@sha256:1fde8efee875…`, 283 MB, already cached) terminating **RFC 9298
CONNECT-UDP over HTTP/3** with `envoy.yaml` (adapted from upstream `configs/terminate_http3_connect_udp_dns_resolution.yaml`):
a **second MASQUE proxy** for the port's `--masque` (Part B), next to `curlreview/masque-udp:1` (masque-go). A
different implementation (Envoy's QUICHE stack, not quic-go) and the **default well-known URI template**
`https://<proxy>/.well-known/masque/udp/{target_host}/{target_port}/`; targets are resolved by the dynamic forward proxy.

- Port 4433/udp (HTTP/3 only). Map with `-p 127.0.0.1:<P>:4433/udp`.
- Certificate: `/certs/envoy-proxy.pem` + `/certs/envoy-proxy.key`, made at run time with
  `docker/masque-udp/mkcerts.sh` (never committed). `allow_extended_connect` logs a "work-in-progress" warning; harmless.
- Any target host and port is allowed (no ACL).

## Run (Git Bash)

    C=<scratch dir>; mkdir -p $C/mq
    MSYS_NO_PATHCONV=1 docker run --rm -v "$(cygpath -w $C/mq):/w" -v "$(cygpath -w $PWD/docker/masque-udp/mkcerts.sh):/mkcerts.sh:ro" \
      curlreview/masque-udp:1 sh /mkcerts.sh /w envoy-proxy masque-target
    docker network create <id>-net
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-mq-target --network <id>-net --network-alias masque-target \
      -v "$(cygpath -w $C/mq):/certs:ro" -v "$(cygpath -w $PWD/docker/masque-udp/Caddyfile.target):/etc/caddy/Caddyfile:ro" caddy:2.11.9-alpine
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-envoy --network <id>-net --network-alias envoy-proxy -p 127.0.0.1:<P>:4433/udp \
      -v "$(cygpath -w $C/mq):/certs:ro" -v "$(cygpath -w $PWD/docker/envoy-connect-udp/envoy.yaml):/etc/envoy/envoy.yaml:ro" \
      envoyproxy/envoy:v1.39.6 -c /etc/envoy/envoy.yaml
    MSYS_NO_PATHCONV=1 docker run --rm --network <id>-net -v "$(cygpath -w $C/mq):/certs:ro" -e SSL_CERT_FILE=/certs/ca.pem \
      curlreview/masque-udp:1 masque-client -t 'https://envoy-proxy:4433/.well-known/masque/udp/{target_host}/{target_port}/' \
      https://masque-target:443/hello

For the port on the host: template `https://localhost:<P>/.well-known/masque/udp/{target_host}/{target_port}/`, trust
`$C/mq/ca.pem` (the leaf has SAN `localhost` and `127.0.0.1`), and a target the Envoy container can reach.

Clean up: `docker rm -fv <id>-envoy <id>-mq-target; docker network rm <id>-net`.

## Smoke results (2026-12-04, P=39840)

| Client | Request | Result |
|---|---|---|
| masque-client (masque-go, `curlreview/masque-udp:1`) | the run command above | `dialed connection … <-> 172.22.0.2:443`, `HTTP status: 200`, `hello over HTTP/3 via CONNECT-UDP HTTP/3.0` |
| masque-client | via the **host-published** UDP port: `--add-host envoy-proxy:host-gateway`, template `https://envoy-proxy:39840/.well-known/…` | same 200 |
| masque-client | masque-go's template `https://envoy-proxy:4433/masque?h={target_host}&p={target_port}` | `masque: server responded with 404` |

Limits: no reference client (Git for Windows and WSL curl have no HTTP/3; C curl has no MASQUE), so the only client is
masque-go's. The target is Caddy over HTTP/3, so the tunnel carried a full QUIC connection. No authentication or
target ACL is configured; Envoy's own error replies for unreachable targets were not tested.
