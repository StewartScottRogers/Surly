# curlreview/ohttp-server:1

`ohttp-server` and `ohttp-client` from **martinthomson/ohttp v0.8.0** (`84f59d0`), built with the pinned
`rust:1.99.0-slim-bookworm@sha256:2c3a22f0…` onto `debian:bookworm-slim`; 144 MB. A **second OHTTP gateway**
(RFC 9458) for the port's `--ohttp-*` options (Part B), next to `curlreview/ohttp-gateway:1`. It is a test server: it
decapsulates the request and **echoes it** (`Received: ---8<--- <request> --->8---`) in an encapsulated 200; it does
not forward to a target.

| Port | What |
|---|---|
| 9443 | HTTPS only. `POST /` with `message/ohttp-req` |
| 9444 | HTTPS, the key list at `/ohttp-keys` (served by `openssl s_server -WWW`, so `Content-type: text/plain`) |

At every start: a self-signed certificate (SAN `localhost`, `ohttp-server`, `127.0.0.1`) in `/tmp/tls/cert.pem`, and
a new KeyConfig (key id 0, X25519, HKDF-SHA256, AES-128-GCM and ChaCha20-Poly1305), printed as `Config: <hex>`.
`-e INDETERMINATE=1` makes replies use indeterminate-length binary HTTP. Any other command runs instead
(`ohttp-client …`).

## Run

    docker build -t curlreview/ohttp-server:1 docker/ohttp-server
    docker network create <id>-net
    docker run -d --name <id>-ohs --network <id>-net --network-alias ohttp-server \
      -p 127.0.0.1:<P>:9443 -p 127.0.0.1:<P+1>:9444 curlreview/ohttp-server:1
    docker cp <id>-ohs:/tmp/tls/cert.pem ohs-cert.pem
    curl --cacert ohs-cert.pem --ssl-no-revoke -o ohs-keys.bin https://localhost:<P+1>/ohttp-keys
    printf 'GET /hello HTTP/1.1\r\nHost: example\r\n\r\n' > req.txt
    MSYS_NO_PATHCONV=1 docker run --rm --network <id>-net -i -v "$(cygpath -w $PWD):/w:ro" curlreview/ohttp-server:1 \
      ohttp-client --trust /w/ohs-cert.pem https://ohttp-server:9443/ $(xxd -p -c 2000 ohs-keys.bin) < req.txt

Clean up: `docker rm -fv <id>-ohs; docker network rm <id>-net`.

## Smoke results (2026-12-04, P=39830)

| Client | Request | Result |
|---|---|---|
| Git for Windows curl 8.22 | `--cacert ohs-cert.pem --ssl-no-revoke https://localhost:39831/ohttp-keys` | 200, 47 bytes: `002d 00 0020 …` (one length-prefixed X25519 config), `Content-type: text/plain` |
| ohttp-client 0.8.0 | the run command above | `Request: 0000200001…`, decapsulated `HTTP/1.1 200 Reason`, body echoes `GET /hello` / `host: example` |
| ohttp-client 0.8.0 | same, one byte of the public key changed | `Error: … Status(422)` |
| Git for Windows curl 8.22 | `-H "content-type: message/ohttp-req" --data-binary garbage https://localhost:39830/` | 422 `Error: Truncated` |
| ohttp-client 0.8.0 via `curlreview/ohttp-relay:1` | `http://<relay>:3000/` with `GATEWAY_URL=https://ohttp-server:9443/` | same echoed 200 (see `docker/ohttp-relay`) |

Limits: echo only (no target fetch: use `curlreview/ohttp-gateway:1` for that). The key list is served as
`text/plain`, not `application/ohttp-keys`, so a client that checks the media type will refuse it; the bytes are
correct. Failures are an outer 422, not an encapsulated error. TLS only, self-signed.
