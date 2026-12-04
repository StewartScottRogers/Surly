# curlreview/pyftpdlib:1

pyftpdlib **2.2.0** on `python:3.12.16-slim`
(`python@sha256:191083cdf6c7bda8c76158983163ead5d5cf7b77cf3033e805bb0f5296f51b4b`) with a scriptable handler
(`server.py`) for the FTP corners real servers rarely show:

| User (password `secret`, test value) | Behaviour |
|---|---|
| `test` | normal login, UNIX `ls -l` LIST |
| `dos` | **MS-DOS / IIS style LIST** (`12-02-26  11:29PM       <DIR>          sub`) |
| `acct` | PASS answers **`332 Need account for login.`**; `ACCT acct1` → 230, any other account → 530 |
| `anonymous` | read-only (set `ANON=0` to turn off) |

Files: `/hello.txt` ("hello from pyftpdlib"), `/sub/file.txt` ("nested file"), copied from `data/`.

Env: `PORT` (listen, default 21), `PASV_MIN`/`PASV_MAX` (passive range, default 30000-30009), `PASV_ADDRESS`
(default 127.0.0.1), `FTP_PASS`, `FTP_ACCOUNT` (default `acct1`), `LIST_STYLE_TEST=msdos` (MS-DOS LIST for `test`
too). Set the listen and passive ports to numbers in your range and publish them 1:1.

## Build and run

    docker build -t curlreview/pyftpdlib:1 docker/pyftpdlib
    docker run -d --name <id>-pyftpd -e PORT=<P> -e PASV_MIN=<P+1> -e PASV_MAX=<P+9> \
      -p 127.0.0.1:<P>-<P+9>:<P>-<P+9> curlreview/pyftpdlib:1

Clean up with `docker rm -fv <id>-pyftpd`.

## Smoke results (2026-12-04, ports 39300-39309)

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `curl ftp://127.0.0.1:39300/hello.txt -u test:secret` | file, exit 0 |
| Git for Windows curl 8.22 | `curl ftp://127.0.0.1:39300/ -u dos:secret` | `12-02-26  11:29PM                   21 hello.txt` / `… <DIR>          sub` |
| Git for Windows curl 8.22 | same with `-l` | `hello.txt`, `sub` (NLST unaffected) |
| Git for Windows curl 8.22 | `…/sub/file.txt -u acct:secret --ftp-account acct1` | `nested file`, exit 0 |
| Git for Windows curl 8.22 | same without `--ftp-account` | `(67) ACCT requested but none available` |
| Git for Windows curl 8.22 | same with `--ftp-account wrong` | `(11) ACCT rejected by server: 530` |
| Git for Windows curl 8.22 | `-u test:bad` | `(67) Access denied: 530` |
| Git for Windows curl 8.22 | anonymous GET / anonymous `-T` | exit 0 / `(25) Failed FTP upload: 550` |
| WSL curl 8.18 | `…/sub/file.txt -u acct:secret --ftp-account acct1` | `nested file`, exit 0 |

## Limits

- Plain FTP only (no TLS). Use ProFTPD, vsftpd or ftpserver for FTPS.
- The curl tool has no FTP wildcard option, so C curl never parses the MS-DOS LIST; the `dos` user only shows the
  raw listing. It is useful for the port if it parses LIST lines (wildcards, `--ftp-…` features), judged against
  the C curl `ftplistparser` rules.
- The MS-DOS LIST uses the files' build-time dates (`12-02-26`).
