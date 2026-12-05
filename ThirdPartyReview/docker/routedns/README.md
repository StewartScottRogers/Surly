# curlreview/routedns:1

[RouteDNS](https://github.com/folbricht/routedns) **v1.0.4** (Go): the binary from
`folbricht/routedns:v1.0.4@sha256:4def37c0ef5a47c0195376f455137c3e7adbf6b4d3fe709f6a18004819615a79` (a scratch image),
copied onto `alpine:3.24.4` with `openssl`, so `start.sh` can make a self-signed P-256 certificate at every start
(nothing secret in the image or the repo). One server, **every DNS transport**, no internet needed.

`config.toml`: listeners UDP+TCP 53, DoT 853/tcp, DoQ 853/udp, DoH 443 (HTTP/1.1 and HTTP/2 over TLS), DoH3 1443/udp
(DoH over QUIC), DoH over plain HTTP 8080 (`no-tls`), DTLS 8853/udp. A router sends everything to static responders:
`www.example.test` A 127.0.0.1 / AAAA ::1, `txt.example.test` TXT "hello from routedns", anything else NXDOMAIN.

Build: `docker build -t curlreview/routedns:1 .`

Run:

    docker run -d --name <id>-routedns -p 127.0.0.1:<P>:53/udp -p 127.0.0.1:<P>:53/tcp \
      -p 127.0.0.1:<P+1>:853 -p 127.0.0.1:<P+1>:853/udp -p 127.0.0.1:<P+2>:443 -p 127.0.0.1:<P+3>:1443/udp \
      -p 127.0.0.1:<P+4>:8080 -p 127.0.0.1:<P+5>:8853/udp curlreview/routedns:1

Smoke (2026-12-02; kdig from `cznic/knot:v3.6.2` via `host.docker.internal`):

    kdig -p <P> / +tcp / -p <P+1> +tls / -p <P+1> +quic / -p <P+2> +https  www.example.test A -> 127.0.0.1 on each
    kdig -p <P> nope.example.test A                 -> NXDOMAIN
    Git for Windows curl --doh-url https://127.0.0.1:<P+2>/dns-query --doh-insecure http://www.example.test:<P+4>/
                                                    -> resolves (::1 and 127.0.0.1), HTTP/1.1 400 from the DoH port
    Git for Windows curl --doh-url http://127.0.0.1:<P+4>/dns-query …   -> resolves (debug build only, see Gotchas)
    WSL curl --doh-url https://… --doh-insecure     -> resolves
    byo-curl --http3-only -k "https://host.docker.internal:<P+3>/dns-query?dns=<b64url query>"
                                                    -> HTTP/3 200 application/dns-message, A 127.0.0.1 (DoH3)

Gotchas:
- curl sends DoH requests over TCP even with `--http3-only` (that flag applies to the target URL only), so
  `--doh-url` cannot reach the DoH3 listener; test DoH3 with a direct `?dns=` GET.
- Only debug builds of curl (Git for Windows) accept `http://` DoH URLs; release builds (WSL) refuse with
  "DoH request Unsupported protocol".
- DTLS (RFC 8094) listener starts but is untested: kdig has no DTLS client.
- quic-go logs a UDP buffer size warning; harmless.
- The certificate changes every start: use `-k`/`--doh-insecure`, or mount `/tls` with `server.crt`/`server.key`.

Re-checked 2026-12-04: kdig +tcp `www.example.test` -> 127.0.0.1, `nope.example.test` -> NXDOMAIN, Git for Windows curl `--doh-url https://…/dns-query --doh-insecure` resolves; unchanged.
