# linuxserver/wireguard:1.0.20260223-r0-ls130

A real WireGuard server (kernel `wg0` inside Docker Desktop's VM, wg-quick, linuxserver.io image) for the port's
`--wireguard` option (Part B): a peer must complete the Noise handshake against the published UDP port and then reach
an HTTP listener at the server's tunnel address. Digest
`linuxserver/wireguard@sha256:10db56ad834f94541307d5dfdbe87370e26d155bb341a5bf65789f970f24ab5c`, 168 MB.

Needs `--cap-add NET_ADMIN` (no `--privileged`, no host module load: Docker Desktop's kernel has WireGuard).
`PEERS=1` makes the server and one peer config at every start in `/config` (keys stay in the container; copy the peer
config to the scratch dir only, never into the repo).

## Run (Git Bash)

    docker run -d --name <id>-wg --cap-add NET_ADMIN -e PUID=1000 -e PGID=1000 -e SERVERURL=127.0.0.1 -e SERVERPORT=<P> \
      -e PEERS=1 -e INTERNAL_SUBNET=10.13.13.0 -e ALLOWEDIPS=10.13.13.0/24 -e LOG_CONFS=false \
      -p 127.0.0.1:<P>:51820/udp --sysctl net.ipv4.conf.all.src_valid_mark=1 linuxserver/wireguard:1.0.20260223-r0-ls130
    # an HTTP target at the tunnel address (the image has no httpd/python; OpenBSD nc is there):
    MSYS_NO_PATHCONV=1 docker exec -d <id>-wg sh -c 'while true; do printf "HTTP/1.0 200 OK\r\nContent-Length: 21\r\n\r\nhello-over-wireguard\n" | nc -l -p 8000 -q 1; done'
    docker cp <id>-wg:/config/peer1/peer1.conf <scratch>/wgc/wg0.conf     # Endpoint = 127.0.0.1:<P>, Address 10.13.13.2

The port on the host uses `peer1.conf` as is (endpoint `127.0.0.1:<P>`) and requests `http://10.13.13.1:8000/`.
Port 8080 on the tunnel address is CoreDNS's health endpoint (Go `404 page not found`), not the test target.

Reference peer (a second copy of the image as client; drop the `DNS =` line, point the endpoint at the host port, and
keep only `wg0.conf` in the mounted folder — a second `.conf` there makes both tunnels fail with
`RTNETLINK answers: Address in use`):

    sed -i '/^DNS/d; s/^Endpoint.*/Endpoint = host.docker.internal:<P>/' <scratch>/wgc/wg0.conf
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-wgc --cap-add NET_ADMIN --add-host host.docker.internal:host-gateway \
      -e PUID=1000 -e PGID=1000 -v "$(cygpath -w <scratch>/wgc):/config/wg_confs" \
      --sysctl net.ipv4.conf.all.src_valid_mark=1 linuxserver/wireguard:1.0.20260223-r0-ls130
    MSYS_NO_PATHCONV=1 docker exec <id>-wgc curl -s http://10.13.13.1:8000/

Clean up: `docker rm -fv <id>-wgc <id>-wg` and delete `<scratch>/wgc` (it holds a private key).

## Smoke results (2026-12-04, P=39880)

| Client | Check | Result |
|---|---|---|
| wg-quick peer container via the **host-published** UDP port | `ping -c 2 10.13.13.1` | 2/2 received; server `wg show wg0 latest-handshakes` non-zero, endpoint `172.17.0.1:<port>` |
| same peer | `curl http://10.13.13.1:8000/` | 200 `hello-over-wireguard` |
| peer whose `[Peer] PublicKey` is a random key | same curl | no handshake, curl exit 28 (timeout) |

Limits: no reference curl can speak WireGuard; the peer is the same wg-quick stack in a container, reaching the server
through `host-gateway` → the published `127.0.0.1:<P>/udp`. That a Windows-host process (the port) reaches it is
**Probable**: the peer used the same published `127.0.0.1:<P>/udp` path, but no Windows WireGuard client was run.
