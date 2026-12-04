# adguardhome (no build): AdGuard Home v0.107.80

`adguard/adguardhome:v0.107.80` (digest `sha256:e2e1b48c832f7705be915873f95de0d5114de573736441d7f2923a8a6293027c`).
A filtering DNS server (Go, dnsproxy inside) with DoH over **HTTP/1.1 and HTTP/2**, DoH over **plain HTTP**, DoT, DoQ,
rewrites and block rules. Upstream is Quad9 DoH (needs internet) for names that are not rewritten.

`setup.sh <container> <setup port> <web port>` does the first-run wizard by API and then: admin user `admin` /
`adguard-test-1` (test value), rewrite `www.example.test` → 127.0.0.1, rule `||blocked.example.test^` (answers 0.0.0.0),
TLS with a self-signed P-256 certificate made in a temp dir by `openssl` and deleted after upload (nothing stored
here), and `http.doh.insecure_enabled: true` (DoH over plain HTTP on the web port), then restarts the container.
Run it from Git Bash with Git's `curl.exe` on `PATH`, or from WSL.

Run (Git Bash):

    docker run -d --name <id>-adguard -p 127.0.0.1:<P>:53/udp -p 127.0.0.1:<P>:53/tcp -p 127.0.0.1:<P+1>:3000 \
      -p 127.0.0.1:<P+2>:80 -p 127.0.0.1:<P+3>:443 -p 127.0.0.1:<P+4>:853 -p 127.0.0.1:<P+4>:853/udp \
      adguard/adguardhome:v0.107.80
    PATH="/c/Program Files/Git/ucrt64/bin:$PATH" sh docker/adguardhome/setup.sh <id>-adguard <P+1> <P+2>

Smoke (2026-12-02; kdig from `cznic/knot:v3.6.2` via `host.docker.internal`):

    kdig -p <P> www.example.test A +short           -> 127.0.0.1 (rewrite)
    kdig -p <P> blocked.example.test A +short       -> 0.0.0.0 (block rule)
    kdig -p <P+4> +tls / +quic www.example.test A   -> 127.0.0.1 over TLS and over QUIC (DoQ works via host.docker.internal)
    kdig -p <P+3> +https www.example.test A         -> 127.0.0.1
    Git for Windows curl --doh-url https://127.0.0.1:<P+3>/dns-query --doh-insecure http://www.example.test:<P+2>/
                                                    -> "Trying 127.0.0.1", HTTP/1.1 302 (the web UI)
    WSL curl, same                                  -> same
    Git for Windows curl --doh-url http://127.0.0.1:<P+2>/dns-query http://www.example.test:<P+2>/   -> resolves
    WSL curl --doh-url http://…                     -> exit 6 "DoH request Unsupported protocol" (see Gotchas)
    --doh-url https://… without --doh-insecure      -> exit 6 (both)

Gotchas:
- **Only debug builds of curl allow `http://` DoH URLs.** Release libcurl restricts DoH requests to HTTPS
  (`--trace-config doh` shows `DoH request Unsupported protocol`). Git for Windows curl is a debug build, so it works;
  WSL curl does not. Do not compare the port's plain-HTTP DoH against WSL curl.
- The TLS API wants the PEM certificate and key **base64-encoded** (`certificate_chain`, `private_key`).
- The plain-HTTP DoH switch is `http.doh.insecure_enabled` in `AdGuardHome.yaml` (older docs say
  `tls.allow_unencrypted_doh`, which v0.107.80 silently drops); it needs a restart.
- The setup wizard port (3000) stops answering after the install; the UI and API move to the web port (80).
- Rewrites answer with TTL 10.

Re-confirmed 2026-12-04 (ports 39440-39444, `setup.sh` OK): Git for Windows `--doh-url` https (`--doh-insecure`) and plain http both 302 via 127.0.0.1; WSL https 302.
- `blocked.example.test` answers 0.0.0.0, and **WSL curl connects 0.0.0.0 to localhost**, so a request through the
  block rule still succeeds (exit 0) if something listens on that port. Use a port with no listener to see the block.
