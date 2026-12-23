# bind9 (no build): ISC BIND 9.20 with a DNSSEC-signed zone

`internetsystemsconsortium/bind9:9.20@sha256:978201d91548ec63c3b1c1befd5e6a3c9fa127f79f9058fd82d8e3493fe90ce1`
(BIND **9.20.31**, Alpine 3.24). `9.20` is a rolling tag: always use the digest. An authoritative server (no recursion)
for `example.test`, **signed at start** by `dnssec-policy default` + `inline-signing` (one ECDSAP256SHA256 CSK made
inside the container each start; nothing secret is stored here). One server for UDP, TCP, DoT and DoH with DNSSEC.

Files: `named.conf`, `db.example.test` (unsigned zone: `www` A 127.0.0.1 + AAAA ::1, `v4only` A, MX, `txt` TXT
"hello from bind9", apex HTTPS record), `start.sh` (copies config and zone into the container's volumes, then runs
`named -f -g`).

Ports: 53 UDP/TCP; 853 DoT and 443 DoH (TLS `ephemeral`: a self-signed certificate generated at start); 8053 DoH over
cleartext **HTTP/2 only** (h2c). BIND's DoH is HTTP/2 only (nghttp2), GET and POST on `/dns-query`.

Run (Git Bash):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-bind9 -v "<path to Surly>\DockerServerTests\docker\bind9:/cfg:ro" \
      --entrypoint sh -p 127.0.0.1:<P>:53/udp -p 127.0.0.1:<P>:53/tcp -p 127.0.0.1:<P+1>:853 \
      -p 127.0.0.1:<P+2>:443 -p 127.0.0.1:<P+3>:8053 \
      internetsystemsconsortium/bind9:9.20@sha256:978201d91548ec63c3b1c1befd5e6a3c9fa127f79f9058fd82d8e3493fe90ce1 /cfg/start.sh

Smoke (2026-12-02; kdig from `cznic/knot:v3.6.2` via `host.docker.internal`, delv inside the container, WSL curl 8.18):

    kdig -p <P> +dnssec www.example.test A          -> NOERROR, A 127.0.0.1 + RRSIG A 13 (ECDSAP256SHA256)
    kdig -p <P> +tcp +dnssec example.test DNSKEY    -> DNSKEY 257 3 13
    kdig -p <P+1> +tls txt.example.test TXT         -> TLS1.3, "hello from bind9"
    kdig -p <P+2> +https txt.example.test TXT       -> HTTP/2-POST status 200, "hello from bind9"
    kdig -p <P> example.test AXFR                   -> signed zone (24 RRSIG/NSEC records)
    delv @127.0.0.1 -a ta.conf +root=example.test www.example.test A   -> "; fully validated"
      (ta.conf = trust-anchors { example.test static-key <flags proto alg "key">; }; built from dig DNSKEY +short)
    wsl curl --doh-url https://127.0.0.1:<P+2>/dns-query --doh-insecure http://www.example.test:<port>/
                                                    -> resolves www to ::1 and 127.0.0.1, connects
    same without --doh-insecure                     -> exit 6
    wsl curl --doh-url http://127.0.0.1:<P+3>/dns-query …   -> exit 6 (curl's DoH over http:// is HTTP/1.1; BIND h2c only)
    Git for Windows curl --doh-url https://…        -> exit 6 (no HTTP/2)

Gotchas:
- Git for Windows curl cannot use BIND's DoH at all (HTTP/2 only). Use WSL curl for Part A `--doh-url`.
- The keys change at every start, so trust anchors must be read from the running server (`dig DNSKEY`).
- `dnssec-policy default` uses NSEC (not NSEC3). For NSEC3 add a `dnssec-policy` with `nsec3param`.
- No recursion: only names under `example.test` resolve.

Re-confirmed 2026-12-04 (ports 39420-39423): kdig `+dnssec` A + RRSIG; WSL `--doh-url https://…:<P+2>/dns-query --doh-insecure http://v4only.example.test:<port>/` 302 via 127.0.0.1; without `--doh-insecure` 6; unknown name 6; Git for Windows 6 (no HTTP/2).
- Seen 2026-12-04: the same WSL DoH command sometimes gave exit 6 ("Could not resolve host") and then passed on the
  next four tries, including once ~1 minute after start. Retry before calling a DoH resolve failure a port bug.
