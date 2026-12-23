# knot-resolver (no build): Knot Resolver 6.5.1

`cznic/knot-resolver:v6.5.1` (digest `sha256:4dc5df4259115da4ec317de1a7435badf43520087f0fb805e0916da6df515e6d`).
A **recursive, DNSSEC-validating** resolver (needs outbound DNS to the root servers) with DoT, DoH over HTTP/2
(`doh2`) and **legacy DoH over HTTP/1.1** (`doh-legacy`), plus two local records. TLS uses an ephemeral self-signed
certificate that kresd makes at every start (nothing stored here).

`config.yaml` listens on 0.0.0.0 (the image default is `lo` only, unreachable through `-p`): 53 UDP/TCP, 853 DoT,
443 `doh2`, 4443 `doh-legacy`. Local data: `www.example.test` A 127.0.0.1, `txt.example.test` TXT
"hello from knot-resolver". `do-ipv6: false` (Docker Desktop has no IPv6 route).

Run (Git Bash):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-kres \
      -v "<path to Surly>\DockerServerTests\docker\knot-resolver\config.yaml:/etc/knot-resolver/config.yaml:ro" \
      -p 127.0.0.1:<P>:53/udp -p 127.0.0.1:<P>:53/tcp -p 127.0.0.1:<P+1>:853 -p 127.0.0.1:<P+2>:443 \
      -p 127.0.0.1:<P+3>:4443 cznic/knot-resolver:v6.5.1

Smoke (2026-12-02; kdig from `cznic/knot:v3.6.2` via `host.docker.internal`):

    kdig -p <P> www.example.test A +short           -> 127.0.0.1 (local data)
    kdig -p <P> +dnssec isc.org A                   -> Flags: qr rd ra ad (validated recursion)
    kdig -p <P> +dnssec dnssec-failed.org A         -> SERVFAIL, EDE 9 (DNSKEY Missing)
    kdig -p <P+1> +tls / -p <P+2> +https / -p <P+3> +https txt.example.test TXT -> "hello from knot-resolver"
    Git for Windows curl --doh-url https://127.0.0.1:<P+3>/dns-query --doh-insecure http://www.example.test:<x>/
                                                    -> resolves, "Trying 127.0.0.1:<x>" (HTTP/1.1 DoH works)
    Git for Windows curl --doh-url https://127.0.0.1:<P+2>/dns-query …  -> exit 6 (doh2 is HTTP/2 only)
    WSL curl --doh-url https://127.0.0.1:<P+2>/dns-query and <P+3> --doh-insecure -> both resolve

Gotchas:
- Use `doh-legacy` (port 4443 here) for Git for Windows curl; `doh2` needs an HTTP/2 client.
- Both DoH kinds answer on `/dns-query` (and `/doh`).
- Runs as root inside (the launcher warns); one worker is enough.
- A DNSSEC-bogus test needs internet (`dnssec-failed.org`); offline, recursion fails with SERVFAIL for every name.

Re-confirmed 2026-12-04 (ports 39430-39433): Git for Windows `--doh-url` on doh-legacy 302 via 127.0.0.1, on doh2 exit 6; WSL on doh2 302; `dnssec-failed.org` SERVFAIL EDE 9.
