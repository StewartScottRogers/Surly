# Rainbow IPFS gateway — `ghcr.io/ipfs/rainbow:v1.24.1`

Pulled image (🟢, `ghcr.io/ipfs/rainbow@sha256:4456aefbe0979d1bb24ced8d4953cf8dbece3251fc8833b1873fab4b2fa131…`): a
second IPFS HTTP gateway (besides kubo's own), with a **path gateway** on `127.0.0.1`, a **subdomain gateway** on
`localhost` (`<cidv1>.ipfs.localhost`), and trustless responses (`?format=raw`, `application/vnd.ipld.car`). Fully
offline: no libp2p, no bitswap, no DHT, no delegated routing; blocks come from an offline kubo used as a trustless
**remote backend**.

Run:

    docker network create <id>-net
    docker run -d --name <id>-kubo --network <id>-net ipfs/kubo:v0.43.2 daemon --offline
    docker exec <id>-kubo sh -c 'mkdir -p /tmp/d/sub && echo "hello from kubo via rainbow" > /tmp/d/hello.txt \
      && echo nested > /tmp/d/sub/n.txt && ipfs add -Q -r /tmp/d'          -> prints <CID>
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-rainbow --network <id>-net -p 127.0.0.1:<P>:8090 \
      -e RAINBOW_GATEWAY_LISTEN_ADDRESS=0.0.0.0:8090 -e RAINBOW_LIBP2P=false -e RAINBOW_BITSWAP=false \
      -e RAINBOW_DHT_ROUTING=off -e RAINBOW_HTTP_ROUTERS= -e RAINBOW_BOOTSTRAP= \
      -e RAINBOW_REMOTE_BACKENDS=http://<id>-kubo:8080 -e RAINBOW_REMOTE_BACKENDS_MODE=block \
      -e RAINBOW_GATEWAY_DOMAINS=127.0.0.1 -e RAINBOW_SUBDOMAIN_GATEWAY_DOMAINS=localhost ghcr.io/ipfs/rainbow:v1.24.1

Smoke (2026-12-02, Git for Windows curl 8.22 and WSL curl 8.18):

    curl http://127.0.0.1:<P>/ipfs/<CID>/hello.txt                       -> hello from kubo via rainbow
    curl http://localhost:<P>/ipfs/<CID>/hello.txt                       -> 301 to http://<cidv1>.ipfs.localhost:<P>/hello.txt
    curl -L http://localhost:<P>/ipfs/<CID>/hello.txt                    -> hello from kubo via rainbow (*.localhost resolves)
    curl "http://127.0.0.1:<P>/ipfs/<CID>/hello.txt?format=raw"           -> 200 application/vnd.ipld.raw
    curl -H "Accept: application/vnd.ipld.car" http://127.0.0.1:<P>/ipfs/<CID> -> 200 application/vnd.ipld.car; version=1; order=dfs; dups=n
    curl --ipfs-gateway http://127.0.0.1:<P> ipfs://<CID>/hello.txt      -> hello from kubo via rainbow (also sub/n.txt)
    curl -L --ipfs-gateway http://localhost:<P> ipfs://<CID>/sub/n.txt   -> the 301 body, exit 0 (see gotchas)

Gotchas:
- **Neither reference curl follows the subdomain gateway's 301 for `ipfs://` URLs, even with `-L`** (both print the
  "Moved Permanently" body and exit 0). Use the path gateway (`127.0.0.1`) with `--ipfs-gateway`; use the
  subdomain host only with plain `http://` URLs and `-L`.
- The gateway listens on 127.0.0.1 inside the container by default: set `RAINBOW_GATEWAY_LISTEN_ADDRESS`.
- A CID the backend does not have gives 500 after the backend timeout (~30 s), not 404; a malformed CID gives 400.
- Rainbow still logs its autoconf URL (`conf.ipfs-mainnet.org`); with the settings above it does not need it.

Re-confirmed 2026-12-04 (port 39490): Git and WSL `--ipfs-gateway http://127.0.0.1:<P> ipfs://<CID>/…` give the file; `-L` subdomain via localhost OK; CAR 200; malformed CID 400; a missing file inside a known directory gives **404** immediately (only an unknown CID waits for the 500).
