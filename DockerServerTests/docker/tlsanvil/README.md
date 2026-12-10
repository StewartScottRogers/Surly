# ghcr.io/tls-attacker/tlsanvil:v1.7.1

TLS-Anvil (RUB NDS): ~450 RFC-derived TLS 1.2/1.3 test templates. In **client mode** it is the TLS **server**, and
before every handshake it runs a trigger script that must make the client under test connect. Image ~1 GB
(Ubuntu 26.04, Java 21, `curl`, `wget`, `bash` inside). Digest
`sha256:7137ab5b38cde07c697b9950a55bb1361e367b67cb328a11f7581d6f9272042a`.

The port runs on the Windows host, so the trigger has to cross from the container to the host:

```
TLS-Anvil (container) --runs--> trigger.sh --HTTP GET--> trigger-listener.py (host, 127.0.0.1:<T>)
      ^                                                         | starts one client process per GET
      +------------- TLS handshake to 127.0.0.1:<P> <-----------+ (reference curl or the port)
```

- `trigger.sh` (mounted into the container): `curl http://host.docker.internal:<T>/trigger` (override with
  `-e TRIGGER_URL=...`; default port 39041). Returns at once.
- `trigger-listener.py` (host, Python 3 standard library only): on each GET starts the client command given after
  `--` (no shell), kills it after `--timeout` seconds, and appends `n, time, duration, exit code, stderr` to `--log`.
  Docker Desktop's `host.docker.internal` reaches a listener bound to `127.0.0.1` on the host (checked).

## Run (client mode)

```
# 1. host: trigger listener; the client command is what will be tested
python -I docker/tlsanvil/trigger-listener.py --listen <T> --log <dir>/clients.log -- \
  "C:/Program Files/Git/ucrt64/bin/curl.exe" -sSk --ssl-no-revoke -m 10 -o <dir>/body.out https://127.0.0.1:<P>/
# 2. TLS-Anvil
MSYS_NO_PATHCONV=1 docker run -d --name anvil -p 127.0.0.1:<P>:4433 \
  -v "<repo>/docker/tlsanvil/trigger.sh:/trigger/trigger.sh:ro" -v "<dir>/out:/output" \
  -e TRIGGER_URL=http://host.docker.internal:<T>/trigger \
  ghcr.io/tls-attacker/tlsanvil:v1.7.1 -disableTcpDump -strength 1 -parallelHandshakes 1 \
  -outputFolder /output/<run> -identifier <name> client -port 4433 -triggerScript bash /trigger/trigger.sh
```

`-triggerScript` takes a variable number of arguments, so keep it last. Results: `<dir>/out/<run>/report.json`,
`results/`, and `tls-scanner.txt` (feature extraction: versions, cipher suites, groups the client offers).
Stop with `docker rm -fv anvil`, then stop the listener **by its PID** (`taskkill /PID <pid>`).

To drive the port: give the listener the port's `curl.exe` path instead of the reference, with the same
arguments, and use a different `-identifier` and `-outputFolder`. Compare the two `report.json` files test by test
(the reference run is the baseline; Schannel itself fails some tests).

## Smoke results (2026-12-02; P=39040, T=39041; reference = Git for Windows curl 8.22, Schannel)

- Container starts in testing mode: `TLS 1.2 tests: 99 client tests`, `TLS 1.3 tests: 130 client tests`.
- `Waiting for the client to get ready... Client is ready` → `Received Client Hello. Starting Client-Scanner`:
  the trigger chain works and reference curl handshakes with TLS-Anvil.
- Feature extraction finished (~1.5 min): `tls-scanner.txt` shows TLS 1.2 and 1.3 only, 20 cipher suites
  advertised and negotiated. Clients log: completed handshakes end with curl exit 56 (`server closed abruptly
  (missing close_notify)`: TLS-Anvil sends no HTTP reply), refused ones with exit 35.
- Test phase started (`44/452 Tests finished (in 04:02)`, many server-only templates skipped); the run was
  stopped there on purpose (a full run is long and was not required).

## Gotchas

- With `-parallelHandshakes 1` a full run takes a long time (many minutes to hours); plan it as a separate session.
- Use `-disableTcpDump` (no capture privileges needed); add `-exportTraces` to keep the TLS traces.
- `-o NUL` style arguments in the client command create real files; always give `-o <path>`.
- Exit 56 is the "handshake completed" outcome for curl clients here, not a failure.
