# curlreview/coap:1

libcoap 4.3.4a `coap-server-openssl` (Alpine 3.20.9 package `libcoap=4.3.4a-r0`) for the port's `coap` and `coaps` extension protocols.

- Ports: 5683/udp `coap://`, 5683/tcp `coap+tcp://`, 5684/udp `coaps://` (DTLS), 5684/tcp `coaps+tcp://` (TLS).
- DTLS/TLS credentials: PSK identity `curl`, key `secretPSK` (identity hint `curl`). Also a self-signed EC P-256 certificate
  (`/etc/coap/server.pem`, generated at build time: CN coap.test.local, SAN localhost and 127.0.0.1; copy `/etc/coap/cert.pem` out for clients). Client certificates are not required (`-n`). No RPK.
- Resources: `/` (libcoap banner), `/time` (observable clock), `/async`. `-d 20` lets PUT create up to 20 dynamic resources
  (PUT `/smoke`, then GET it back); DELETE removes them.
- The image also holds `coap-client` and `coap-client-openssl`, so it doubles as the reference client.

Build: `docker build -t curlreview/coap:1 .`

Run:

```
docker run -d --name coap -p 127.0.0.1:<P1>:5683/udp -p 127.0.0.1:<P1>:5683/tcp \
  -p 127.0.0.1:<P2>:5684/udp -p 127.0.0.1:<P2>:5684/tcp curlreview/coap:1
```

Smoke (client container on the same docker network). Always pass `--entrypoint sh`: running the image without it starts a second server that never exits.

```
docker run --rm --network <net> --entrypoint sh curlreview/coap:1 -c '
  coap-client -m put -e hello-coap coap://coap/smoke
  coap-client -m get coap://coap/smoke
  coap-client-openssl -m get -u curl -k secretPSK coaps://coap/smoke
  coap-client-openssl -m get -n coaps://coap/smoke
  coap-client -m get coap+tcp://coap/smoke
  coap-client-openssl -m get -u curl -k secretPSK coaps+tcp://coap/smoke'
```

Expected: `hello-coap` from every GET. A wrong PSK (`-k wrong`) fails with `cannot send CoAP pdu`.
