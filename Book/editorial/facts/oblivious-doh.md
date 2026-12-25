<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# oblivious-doh

Probed on Windows with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 (2026-12-24).

- Same names, two meanings: surl `--odoh-proxy` and `--odoh-target` are switches; curl's take the URLs of the two servers and are given together.
- surl serves both on a `dns://` listen URL with `--dns-transport https` and a certificate; without `https` exit 2 `--odoh-target: needs a dns listen URL that serves https (--dns-transport https)`.
- Paths: proxy `/odoh-proxy`, target `/dns-query` (plain DNS over HTTPS too, `--doh-url`), keys `/.well-known/odohconfigs` (404 on a server that is only the proxy).
- `--odoh-key <file>`: 64 hexadecimal digits, same configs after a restart; anything else exit 37. Without it a new key at each start.
- The proxy checks the target's certificate: without `--odoh-proxy-insecure` a self-made one is 502, `Proxy-Status: surl; error=tls_protocol_error`, and curl says only `(6) Could not resolve host`. A target outside loopback: 403, `error=http_request_denied`.
- Surl.Api: `OdohTarget`, `OdohProxy`, `OdohProxyInsecure`, `DnsZones`; `--dns-transport` goes in `AdditionalArguments`. `ObliviousDnsEvent`: `Role`, `Name` (empty at the proxy), `RecordType`, `ResponseCode`, `TargetHost`, `Status`. surl-mcp kind `oblivious_dns`; the proxy's event has no `name` member.
- curl asks AAAA and A, so two events at each half per name.
