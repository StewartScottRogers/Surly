# curlreview/ohttp-relay:1

**thibmeu/ohttp-relay** (TypeScript, its Node.js self-hosted entry point, commit `ccefb8f`; upstream has no tags) on
`node:24.23.0-alpine3.24`; 269 MB. A real **RFC 9458 Oblivious HTTP relay** for the port's `--ohttp-relay` (Part B):
it accepts `POST` with `Content-Type: message/ohttp-req`, forwards the body to one fixed gateway
(`GATEWAY_URL`, required), and passes the gateway reply back. Only `Content-Type` and `Incremental` are forwarded;
client headers are dropped (`src/core.ts` `forwardHeaders`, `stripHopByHop`). The relay never sees plaintext.

- Port 3000 (plain HTTP). Any path. `OPTIONS` → 204 (CORS), other methods → 405, wrong content type → 415.
- Env: `GATEWAY_URL` (http or https), `PORT=3000`, `MAX_REQUEST_SIZE=1048576`, `CORS_ORIGIN=*`. For an HTTPS gateway
  with a test CA, mount the CA and set `NODE_EXTRA_CA_CERTS`.

## Run (chained to a real gateway)

    docker build -t curlreview/ohttp-relay:1 docker/ohttp-relay
    # to curlreview/ohttp-gateway:1 (alias gateway, plain HTTP, forwards to a target):
    docker run -d --name <id>-relay --network <id>-net -p 127.0.0.1:<P>:3000 \
      -e GATEWAY_URL=http://gateway:8080/gateway curlreview/ohttp-relay:1
    # or to curlreview/ohttp-server:1 (alias ohttp-server, HTTPS, echoes the request):
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-relay --network <id>-net -p 127.0.0.1:<P>:3000 \
      -e GATEWAY_URL=https://ohttp-server:9443/ -e NODE_EXTRA_CA_CERTS=/w/ohs-cert.pem \
      -v "$(cygpath -w $PWD):/w:ro" curlreview/ohttp-relay:1

Then point the client at the relay with the gateway's key list (see `docker/ohttp-gateway` and `docker/ohttp-server`
for starting them and fetching keys). The port: `--ohttp-relay http://127.0.0.1:<P>/` with the gateway's keys.

Clean up: `docker rm -fv <id>-relay` (plus the gateway, target and network).

## Smoke results (2026-12-04, P=39833 → ohttp-server, P=39834 → ohttp-gateway)

| Client | Request | Result |
|---|---|---|
| ohttp-client 0.8.0 | `http://<relay>:3000/` + ohttp-server keys, `GET /hello` | decapsulated 200, echoed `GET /hello` / `host: example` |
| ohttp-client 0.8.0 | `http://<relay>:3000/` + ohttp-gateway X25519 key (first 86 hex chars), `GET http://target/hello` | decapsulated 200 `server: Caddy`, body `hello from the OHTTP target` |
| Git for Windows curl 8.22 | `-H "content-type: message/ohttp-req" --data-binary garbage http://127.0.0.1:39833/` | gateway's 422 `Error: Truncated` passed through, plus relay CORS headers |
| Git for Windows curl 8.22 | same with `content-type: text/plain` | 415 |
| Git for Windows curl 8.22 | `GET http://127.0.0.1:39833/` | 405 |

Limits: reference curl cannot encapsulate, so positive requests use ohttp-client inside the Docker network. The relay
adds `access-control-*` headers to every reply. Header stripping was read from the source, not observed on the
gateway side.
