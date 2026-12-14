<!-- Copyright (c) 2026 Stewart Rogers. -->
# Curl bug report: the OpenTelemetry export closes its connection before the collector has answered

From the Surly book's CI, 2026-12-13, against Curl **v0.4.0-preview.22** and Surl v0.1.18. One finding. Re-run on Windows on the same day; CI showed its effect on Linux and Windows.

| # | What | Severity |
|---|---|---|
| 1 | With `--otel-endpoint`, Curl closes the connection to the collector as soon as it has the status line, so the collector's write of the rest of its answer fails | Medium: the span is delivered, but the collector sees a reset connection |

**Fixed** in Curl v0.4.0-preview.24 (BL-6740, Curl ADR-1638), checked 2026-12-14 on Windows with the book's original C# program and a collector that sends the end of its answer 50 ms after the start: preview.23 failed 10 of 10 runs, preview.24 passed 10 of 10.

## 1. The exporter reads the status line and hangs up

**Cause.** `Extended/Features/OpenTelemetry/Curl.Extension.OpenTelemetry.UnitLibrary/Otlp/OtlpHttpExporter.cs`, `ExportAsync` (line 55 at the tag): it returns `Outcome(await ReadStatusLineAsync(...))` inside `await using (connection)`. `ReadStatusLineAsync` stops at the first line feed, one byte at a time, and the connection is disposed with the headers and body unread.

**Expected.** The exporter reads the whole answer (the headers, then the body by `Content-Length`, chunked coding or the end of the connection, with a size limit and the export's time limit) before it closes, as Curl does for every other request. A failure to read the rest after a 2xx status should not turn the export into a failure.

**Observed.** A collector that sends its body a moment after its head gets a connection reset.

**Repro.** `collector.py`:

```python
import socket, threading
def serve(port, collector):
    s = socket.socket(); s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1); s.bind(("127.0.0.1", port)); s.listen()
    while True:
        c, _ = s.accept()
        data = b""
        while b"\r\n\r\n" not in data: data += c.recv(65536)
        if not collector:
            c.sendall(b"HTTP/1.1 200 OK\r\nContent-Length: 3\r\n\r\nok\n"); c.close(); continue
        head, _, body = data.partition(b"\r\n\r\n")
        need = int([l for l in head.lower().split(b"\r\n") if l.startswith(b"content-length:")][0].split(b":")[1])
        while len(body) < need: body += c.recv(65536)
        c.sendall(b"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 2\r\nConnection: close\r\n\r\n")
        c.settimeout(0.1)
        try:
            state = "closed by the client" if c.recv(1) == b"" else "client sent more"
        except socket.timeout:
            state = "client still waiting for the body"; c.sendall(b"{}")
        except OSError as e:
            state = f"reset by the client: {type(e).__name__}"
        print(f"request received whole ({len(body)} bytes); {state}", flush=True); c.close()
threading.Thread(target=serve, args=(18090, False), daemon=True).start()
serve(18091, True)
```

```
python3 collector.py &
curl -s -o out.txt --otel-endpoint http://127.0.0.1:18091/v1/traces http://127.0.0.1:18090/
curl -s -d '{}' http://127.0.0.1:18091/v1/traces
```

| Command | Expected | Observed |
|---|---|---|
| with `--otel-endpoint` | client still waiting for the body | `request received whole (652 bytes); reset by the client: ConnectionResetError`, 5 runs of 5; curl exits 0 |
| the plain `-d` request (control) | client still waiting for the body | `client still waiting for the body`, exit 0 |

**How it was found.** The book's `otel-trace-transfers-with-opentelemetry-in-csharp` hosts a collector on .NET's `HttpListener`. In CI run 49161926006 its `join` case failed twice on Linux (exit 134) and once on Windows. Instrumented, the collector held the span each time, and its write of `{}` had thrown `HttpListenerException: An operation was attempted on a nonexistent network connection`. Delaying the end of the answer by 50 ms makes it fail 8 times of 8; without the delay, 1 run of 50.

**Not claimed.** No span was lost: a raw socket collector received 1,200 of 1,200 through `Curl.Api`, including when the client was disposed right after the body was read. The recipe has a fault of its own (it counts an export only after its answer is written), which the book is fixing; the early close remains after that.

**Suggested test.** A collector that delays its body after the status line sees an orderly close after its last byte, for `Content-Length`, chunked and close-delimited answers.
