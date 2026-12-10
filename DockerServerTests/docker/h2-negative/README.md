# curlreview/h2-negative:1

gRPC's scripted HTTP/2 misbehaviour server (`grpc/grpc` `test/http2_test/`, pinned at commit
`4d052614c1fdd60815db6ce6dc7d63ec391c0988`, Twisted 24.11.0 + hyper-h2 2.6.1) on `python:3.12.16-slim`.
**h2c with prior knowledge only** (no TLS, no Upgrade). One test case per container port:

| Port | Case | What the server does |
|---|---|---|
| 8080 | `data_frame_padding` | answers with heavily padded DATA frames |
| 8081 | `goaway` | answers normally, then GOAWAY (NO_ERROR, last_stream = this stream); the next request must use a new connection |
| 8082 | `max_streams` | SETTINGS_MAX_CONCURRENT_STREAMS = 1 |
| 8083 | `no_df_padding_sanity_test` | normal answer (positive control) |
| 8084 | `ping` | sends PINGs and expects ACKs |
| 8085 | `rst_after_data` | headers + all DATA, then RST_STREAM instead of trailers |
| 8086 | `rst_after_header` | response headers (200), then RST_STREAM at once |
| 8087 | `rst_during_data` | headers + part of the DATA, then RST_STREAM |

The server answers only after it has received a gRPC-framed `SimpleRequest` (except `rst_after_header`, which
reacts to the HEADERS frame alone). That request is `00 00000002 10 0a` (uncompressed, length 2,
`response_size = 10`); the reply body is 19 bytes (5-byte gRPC header + 14-byte `SimpleResponse`). The image holds
it as `/srv/h2/grpc-request.bin` (`docker cp <name>:/srv/h2/grpc-request.bin .`), or write it yourself with
`printf '\000\000\000\000\002\020\012' > grpc-request.bin`. It is not kept in the repo (binary file).

Upstream is Python-2 era code. The Dockerfile downloads the ten files at the pinned SHA and patches only
`dict.has_key()`, one `""` → `b""` buffer and one `/` → `//` (integer slice in `test_rst_during_data.py`); `sitecustomize.py` aliases `collections.MutableMapping` etc. for
h2 2.6.1 (the version gRPC's own interop Dockerfile pins). All pip packages are pinned.

## Build and run

```
docker build -t curlreview/h2-negative:1 docker/h2-negative
docker run -d --name h2neg -p 127.0.0.1:<P>-<P+7>:8080-8087 curlreview/h2-negative:1
```

Clean up with `docker rm -fv h2neg`.

## Smoke results (2026-12-02, WSL curl 8.18; ports 39030-39037)

`G='--http2-prior-knowledge -H content-type:application/grpc -H te:trailers --data-binary @grpc-request.bin'`

| Case | Command | Result |
|---|---|---|
| sanity | `wsl curl $G http://127.0.0.1:39033/x` | HTTP/2 200, 19 bytes, exit 0 |
| padding | `... :39030/x` | HTTP/2 200, 19 bytes, exit 0 |
| goaway | `wsl curl -v $G http://127.0.0.1:39031/a http://127.0.0.1:39031/b` | both 200; `received GOAWAY, error=0, last_stream=1` after each; `num_connects` = 1 for each transfer (second request opened a new connection) |
| max_streams | `wsl curl --parallel --parallel-max 3 $G :39032/a :39032/b :39032/c` | three 200s, 19 bytes each (curl queued streams on the one connection) |
| ping | `... :39034/x` | 200, exit 0 |
| rst_after_data | `... :39035/x` | 200, 19 bytes, **exit 0** (RST_STREAM code 0 after full DATA, no trailers: curl accepts it) |
| rst_after_header | `... :39036/x` | 200, empty body, **exit 0** (RST_STREAM NO_ERROR right after headers: curl ends the transfer cleanly) |
| rst_during_data | `... :39037/x` | 200, **9 of 19 bytes, exit 0**: curl 8.18 accepts RST_STREAM(NO_ERROR) mid-body as a clean end (silent truncation). Record the port's result next to this, do not assume failure is expected. |

Server log after the run: no `Unhandled Error`. (Before the `//` patch, `rst_during_data` crashed in Python and
curl saw exit 16; check `docker logs <name> | grep -c Unhandled` is 0 whenever a result looks odd.)

## Gotchas

- Git for Windows curl has no HTTP/2: use WSL curl as the reference.
- hyper-h2's `reset_stream` sends error code 0 (NO_ERROR); curl 8.18 treats that as a clean end in all
  three RST cases (even mid-body). Compare the port's exit code and body with WSL curl's, not with "must fail".
- `goaway` and `max_streams` keep per-connection state; restart the container between comparison runs if results
  look order-dependent.
- The server logs every disconnect as `Failure ... ConnectionDone`; that is normal Twisted logging, not an error.
