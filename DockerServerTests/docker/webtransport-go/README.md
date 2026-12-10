# martenseemann/webtransport-go-interop:v0.14.0

Second WebTransport server (quic-go / webtransport-go, commit `fa03ec426e23679e64608e9286331ab2759d4ebf`, from the
image's `commit.txt`) for the port's `webtransport` extended protocol, next to `curlreview/webtransport:1` (aioquic).
It is the WebTransport interop-runner endpoint. No build: the image is used as is; `wt-get.py` is an aioquic client
for it, run inside the cached `curlreview/webtransport:1`.

How the endpoint works (from `interop/server.go` at that commit):

- UDP 443, HTTP/3 + WebTransport (draft with `WT-Available-Protocols` / `WT-Protocol` subprotocol negotiation).
  Certificate from `/certs/cert.pem` + `/certs/priv.key` (any self-signed one; the log prints its SHA-256 hash).
- Each **directory** under `/www` is an endpoint `/<dir>`. `PROTOCOLS` = space-separated subprotocols it accepts.
- `TESTCASE`: `handshake` (writes the negotiated protocol to `/downloads/negotiated_protocol.txt`), `transfer`
  (answers the peer: bidi stream `GET <file>` → file body; uni stream `GET <file>` → new uni stream `PUSH <name>\n`
  + body; datagram `GET <file>` → datagram `PUSH <name>\n` + body; files from `/www/<endpoint>/`), and
  `transfer-{unidirectional,bidirectional,datagram}-send` (the server requests files listed in `REQUESTS` from the client).
- **One session per process**: after the first session ends the server exits (code 0). Restart it per test.
- The image's `run_endpoint.sh` runs `/setup.sh` (ns-3 simulator routes, needs `NET_ADMIN`); skip it by starting the
  binary directly, as below. Then no extra capabilities are needed.

Certificates (throwaway, never committed; in a folder `<W>\certs`):

```
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -keyout priv.key -out cert.pem -days 14 \
  -subj "/CN=localhost" -addext "subjectAltName=DNS:localhost,IP:127.0.0.1"; chmod 644 priv.key
```

Run (Git Bash, `MSYS_NO_PATHCONV=1`; `<W>\www\ep1\` holds `hello.txt` and a 50 kB `file1.bin`):

```
docker run -d --name wtgo --network <net> -p 127.0.0.1:<PORT>:443/udp -v "<W>\certs:/certs:ro" -v "<W>\www:/www:ro" \
  -e TESTCASE=transfer -e PROTOCOLS="review-proto-1 review-proto-2" --entrypoint sh \
  martenseemann/webtransport-go-interop:v0.14.0 -c 'mkdir -p /logs /downloads && cd /webtransport-go && exec ./server'
```

Smoke (2026-12-02, all passed):

```
# 1. aioquic client through the host port (what the port will use):
docker run --rm --network host -v "<this dir>:/c:ro" --entrypoint python curlreview/webtransport:1 \
  /c/wt-get.py 127.0.0.1 <PORT> ep1 file1.bin review-proto-1
#  CONNECT status: 200 wt-protocol: "review-proto-1"
#  bidi GET file1.bin: 50000 bytes sha256=<same as the source file>
# 2. The image's own client (quic-go), on the same docker network, server restarted each time:
docker run --rm --network <net> -v "<W>\dl:/downloads" -e TESTCASE=handshake -e PROTOCOLS="review-proto-2" \
  -e REQUESTS="https://wtgo:443/ep1" --entrypoint sh martenseemann/webtransport-go-interop:v0.14.0 \
  -c 'mkdir -p /logs && cd /webtransport-go && ./client'          # (server TESTCASE=handshake) negotiated_protocol.txt = review-proto-2
#  TESTCASE=transfer-bidirectional-receive / transfer-unidirectional-receive with
#  REQUESTS="https://wtgo:443/ep1/file1.bin https://wtgo:443/ep1/hello.txt" -> both files in <W>\dl\ep1, hashes match
#  TESTCASE=transfer-datagram-receive with hello.txt -> received PUSH datagram, hash matches
```

Gotchas:

- `REQUESTS` may name only one endpoint ("webtransport-go currently doesn't support flow control").
- Plain `transfer` on both sides deadlocks (both wait); pair `transfer` with a `*-receive`/`*-send` role.
- Datagram transfer needs files that fit in one datagram (a few hundred bytes).
- quic-go logs "failed to sufficiently increase receive buffer size" in Docker Desktop: harmless.
