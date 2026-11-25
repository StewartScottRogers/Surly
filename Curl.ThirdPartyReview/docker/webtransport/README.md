# curlreview/webtransport:1

HTTP/3 and WebTransport echo server written on aioquic 1.9.2 (`python:3.12.16-slim`), for the port's `webtransport` extension protocol.

- Port: 4433/udp (QUIC, ALPN h3). Map it with `-p 127.0.0.1:<PORT>:4433/udp`.
- Certificate: each start generates a fresh self-signed ECDSA P-256 certificate (10-day validity, SAN localhost, wt.test.local, 127.0.0.1).
  `docker logs` prints its SHA-256 (`generated self-signed cert sha256=...`, usable as a serverCertificateHashes value), and the PEM is at
  `/tmp/cert.pem` (`docker cp <ctr>:/tmp/cert.pem .` for `--cacert`). Mount `/certs/cert.pem` and `/certs/key.pem` to use your own.
- HTTP/3: `GET <any path>` returns 200 `hello from h3 <path>`; `POST /echo` echoes the body.
- WebTransport (extended CONNECT with `:protocol webtransport`; the server answers `sec-webtransport-http3-draft: draft02`) on `/wt` or `/echo`:
  bidirectional streams are echoed on the same stream, unidirectional streams are echoed on a new server uni stream, datagrams are echoed.
  Any other path returns 404. No auth, no Origin check.

Build: `docker build -t curlreview/webtransport:1 .`

Run: `docker run -d --name wt -p 127.0.0.1:<PORT>:4433/udp curlreview/webtransport:1`

Smoke (the aioquic client script in this folder, run inside the image on the same docker network):

```
docker run --rm --network <net> -v "<this dir>/smoke-client.py:/c/smoke-client.py:ro" \
  --entrypoint python curlreview/webtransport:1 -I /c/smoke-client.py wt 4433
```

Expected: `H3 GET: 200 hello from h3 /hello`, `H3 POST echo: posted-body`, `WT CONNECT status: 200`, `WT bidi echo: wt-bidi-hello`,
`WT uni echo: wt-uni-hello`, `WT datagram echo: wt-dgram-hello`, `WT CONNECT /nope status: 404`.

Limitation: the only client verified is aioquic itself, the same QUIC stack as the server. No independent HTTP/3 client was available:
Git for Windows curl, WSL curl 8.18 and Alpine 3.20 curl are all built without HTTP/3. Host UDP port mapping was not exercised from Windows.
