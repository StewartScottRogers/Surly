# technitium/dns-server:15.6.2

Third DNS server family for the port's `dns` extended protocol and `--doh-url`: plain DNS (UDP/TCP), DoH over plain
HTTP/1.1, DoH over HTTPS (HTTP/1.1 and HTTP/2; HTTP/3 enabled), DoT and DoQ from one .NET server. GPL-3.0.
No build: the image is used as is; `setup.sh` configures it through its HTTP API.

Ports inside the container: 53 udp/tcp (DNS), 5380 (web console + API), 80 (DoH over HTTP), 853 tcp (DoT),
853 udp (DoQ), 443 tcp/udp (DoH, DoH3).

Run (Git Bash):

```
MSYS_NO_PATHCONV=1 docker run -d --name tdns \
  -p 127.0.0.1:<P0>:53/udp -p 127.0.0.1:<P0>:53/tcp -p 127.0.0.1:<P1>:5380 -p 127.0.0.1:<P2>:80 \
  -p 127.0.0.1:<P3>:853 -p 127.0.0.1:<P4>:853/udp -p 127.0.0.1:<P5>:443 -p 127.0.0.1:<P5>:443/udp \
  -e DNS_SERVER_DOMAIN=dns.review.test -e DNS_SERVER_ADMIN_PASSWORD=reviewadmin \
  -e DNS_SERVER_OPTIONAL_PROTOCOL_DNS_OVER_HTTP=true -e DNS_SERVER_RECURSION=AllowOnlyForPrivateNetworks \
  technitium/dns-server:15.6.2
sleep 8
MSYS_NO_PATHCONV=1 CURL="/c/Program Files/Git/ucrt64/bin/curl.exe" ./setup.sh tdns <P1>
```

`setup.sh` creates zone `review.test` (`www` A 192.0.2.10 + AAAA 2001:db8::10, `local` A 127.0.0.1, `txt` TXT
`hello-doh`), allows DoH over plain HTTP from any address, and turns on DoT/DoH/DoQ/DoH3 with a throwaway self-signed
P-256 certificate (SAN `dns.review.test`, `localhost`, `127.0.0.1`). It writes the certificate to
`./technitium-dns.crt` for `--cacert`; the key is never kept.

Smoke (2026-12-02, all passed):

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"
"$C" --doh-url http://127.0.0.1:<P2>/dns-query http://local.review.test:<P1>/            # 200 (DoH over HTTP/1.1)
"$C" --doh-url https://localhost:<P5>/dns-query --cacert technitium-dns.crt http://local.review.test:<P1>/   # 200
wsl curl --doh-insecure --doh-url https://127.0.0.1:<P5>/dns-query http://local.review.test:<P1>/          # 200
"$C" -H "Accept: application/dns-message" "http://127.0.0.1:<P2>/dns-query?dns=AAABAAABAAAAAAAAA3R4dAZyZXZpZXcEdGVzdAAAEAAB"  # 200 wire answer
docker run --rm --network host cznic/knot:v3.6.2 kdig @127.0.0.1 -p <P0> www.review.test A +short       # 192.0.2.10
docker run --rm --network host cznic/knot:v3.6.2 kdig @127.0.0.1 -p <P3> +tls txt.review.test TXT +short  # "hello-doh"
docker run --rm --network host cznic/knot:v3.6.2 kdig @127.0.0.1 -p <P4> +quic www.review.test A +short  # 192.0.2.10
```

Gotchas:

- DoH on port 80 answers **403 "supported only on HTTPS"** until `dnsReverseProxyNetworkACL` allows the client
  (by default it is meant for a reverse proxy). `setup.sh` sets it to `0.0.0.0/0,::/0`.
- No `application/dns-json` (JSON) API: a JSON query gets 302 to the help page. Wire format only (GET `?dns=`, POST).
- DoQ via `kdig @host.docker.internal` fails (UDP through Docker Desktop's host alias); `--network host` with
  `127.0.0.1` or a shared docker network works.
- In the setup script, `-o /dev/null` breaks under `MSYS_NO_PATHCONV=1` (curl.exe gets a literal `/dev/null`); it
  uses shell redirection instead, and a temp folder under the current directory, since docker.exe cannot see `/tmp`.
- DoH3 is enabled but not smoke-tested: no HTTP/3 reference client on this machine.
- Recursion is on for private networks only; the smoke uses the local zone, so no internet access is needed.
