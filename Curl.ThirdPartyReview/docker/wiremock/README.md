# wiremock/wiremock:3.13.2-alpine (stubs and socket-level faults)

Pulled image `wiremock/wiremock@sha256:f8c42a38dca3f4a1d7219af11c80438740f39eebb1505b0f029aed743c20e147` (Java, 305 MB).
Request matching (method, path, headers, JSON body), scripted responses, chunked dribble, delays, and **faults**:
`CONNECTION_RESET_BY_PEER`, `EMPTY_RESPONSE`, `MALFORMED_RESPONSE_CHUNK`, `RANDOM_DATA_THEN_CLOSE`. Stubs are added
at run time through the admin API (or mount JSON files at `/home/wiremock/mappings`).

## Run

```
docker run -d --name <id>-wiremock -p 127.0.0.1:<P>:8080 -p 127.0.0.1:<P+1>:8443 wiremock/wiremock:3.13.2-alpine --https-port 8443
for f in CONNECTION_RESET_BY_PEER EMPTY_RESPONSE MALFORMED_RESPONSE_CHUNK RANDOM_DATA_THEN_CLOSE; do
  wsl -e curl -s -X POST http://127.0.0.1:<P>/__admin/mappings \
    -d "{\"request\":{\"method\":\"GET\",\"url\":\"/f/$f\"},\"response\":{\"fault\":\"$f\"}}"; done
wsl -e curl -s -X POST http://127.0.0.1:<P>/__admin/mappings -d '{"request":{"method":"POST","urlPath":"/api",
  "headers":{"X-K":{"equalTo":"v"}},"bodyPatterns":[{"equalToJson":{"a":1}}]},"response":{"status":201,
  "headers":{"Set-Cookie":"s=1"},"jsonBody":{"ok":true},"chunkedDribbleDelay":{"numberOfChunks":3,"totalDuration":300}}}'
```

Clean up with `docker rm -fv <id>-wiremock`.

## Smoke results (2026-12-02, ports 39020-39021; both reference curls agree)

| Path | Host curls (via Docker Desktop port) | curl 8.21 inside the Docker network |
|---|---|---|
| `/f/CONNECTION_RESET_BY_PEER` | **exit 52** `Empty reply from server` | exit 56 `Connection reset by peer` |
| `/f/EMPTY_RESPONSE` | exit 52 | |
| `/f/MALFORMED_RESPONSE_CHUNK` | exit 56 `chunk hex-length char not a hex digit` | |
| `/f/RANDOM_DATA_THEN_CLOSE` | exit 1 `Received HTTP/0.9 when not allowed` | |
| `POST /api` with `X-K: v` and `{"a":1}` | 201, `Set-Cookie: s=1`, chunked `{"ok":true}` | |
| same with `{"a":2}` | 404 (no stub matched) | |
| `https://127.0.0.1:39021/__admin/mappings` (`-k`) | 200 over HTTP/2 | |

## Gotchas

- **Docker Desktop's port forwarder turns a TCP RST into a clean close**: from the host, `CONNECTION_RESET_BY_PEER`
  looks like `EMPTY_RESPONSE` (exit 52). To test a real reset, run the client on the container's network
  (`docker run --rm --network <net> --entrypoint sh curlreview/curl-fedora:1 -c 'curl ...'`) or use a Python mock.
  The port under test runs on the host, so for it the two faults are the same case.
- `--https-port` uses WireMock's built-in self-signed certificate (`-k`).

Re-confirmed 2026-12-04 (ports 39020-39021, WSL curl): the four faults give exit 52 / 52 / 56 / 1 as above.
