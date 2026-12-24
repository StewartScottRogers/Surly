<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# masque

Probed on Windows with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 (2026-12-24).

- surl listens on `masque://host:port/` (UDP and TCP on one port); no certificate is exit 58. Templates: `https://<proxy>/.well-known/masque/udp/{target_host}/{target_port}/` and `.../masque/ip/{target}/{ipproto}/`. Another path 404.
- Loopback targets only, never its own address and port: 403, `Proxy-Status: surl; error=destination_ip_prohibited`, curl exit 7. `--proxy-allow-origin` adds ranges to loopback. A name the proxy cannot find: 502.
- `localhost` as the target timed out (exit 28) when the server listened on 127.0.0.1 only; give the address.
- `--proxy-user`: no login 407. A wrong login is 407 too over the HTTP/1.1 upgrade (surl's masque help says 403).
- curl 0.4.0-preview.31 sends no login with `--masque`, by `--proxy-user`, `--proxy-header` or in the template. Curl's later commit 0e8ffffa24 (BL-7199) sends template credentials: revisit the recipes at the next re-pin. Test a login with the upgrade itself: `--http1.1 -H "Connection: Upgrade" -H "Upgrade: connect-udp" -H "Capsule-Protocol: ?1" -H "Proxy-Authorization: Basic ..."`; 101 is an open tunnel, held until `--max-time` (exit 28).
- Curl's later commit 5dbd98cf36 (BL-7161) refuses TCP under `--masque`: cases `tcp-goes-direct` and `http3-falls-back` of `masque-run-http3-through-a-masque-proxy` will change at the next re-pin.
- Use `-k`, not `--cacert`, through surl's proxy: with `--cacert` 11 of 44 failed, exit 56 `QUIC: the datagram channel failed: The client sent the TLS alert UnexpectedMessage`; with `-k` none of 40, and none of 28 through the Python proxy.
- An account added while it runs (`add_proxy_account`) does not close a proxy that was started with none.
- Surl.Api: `MasqueTunnelEvent` (`SurlEventKind.MasqueTunnel`): `TunnelKind`, `Target`, `State` (opened, closed, refused), `DatagramsFromClient`, `DatagramsToClient`. surl-mcp kind `masque_tunnel`.
