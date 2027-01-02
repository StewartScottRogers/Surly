# Regression checks

Re-runs the acceptance checks of the fitness-review findings against one curl binary (Windows or Linux).

```
python regression.py <path-to-curl> [ID ...]
```

Without IDs every check runs. Each prints `PASS` (acceptance check met), `FAIL`, or `SKIP` with the reason. Exit 0 when
nothing failed, 1 when something did, 2 when the script could not run. A run of nothing but `SKIP` also exits 0, so read
the counts on the last line.

- Needs Python 3 (standard library only) and `openssl` (on Windows, Git's is found). The mocks are inside the script.
- `EXT-348`, `EXT-349`: the libcoap server of `../docker/coap` (built if absent, and then removed afterwards).
  `EXT-352` to `EXT-355`: `martenseemann/webtransport-go-interop:v0.14.0`. Without Docker they are skipped, unless you give
  running servers with `--coaps HOST:PORT` and `--webtransport HOST:PORT`. With an external WebTransport server there is no
  server log, so a refusal by curl is reported as `SKIP`, never as `PASS`.
- No container is started under 8 GB of free memory or 20 GB of free disk. Containers are named `s2-rg-<pid>-*` and removed
  with `docker rm -fv`.
- `EXT-346` and `EXT-356` need Node.js, and `EXT-356` also `pwsh` and the .NET SDK (it builds the generated C# program).
- `EXT-345` plants copies of the curl under test (Windows) or two-line shell scripts (Linux) in temporary folders.
- A check proves its server or program is reached before it can report `PASS`.

To add a finding, write a function with `@check("ID")` in `regression.py` that returns `verdict(problems)` and calls
`need(...)` for everything that must hold before the result means anything. When a finding is fixed, keep its check: it
then guards the fix.
