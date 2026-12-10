# Erlang/OTP ssh daemon (SFTP) — `erlang:29.1.3-alpine`

Pulled image (🟢, `erlang@sha256:3dafa493351d5cb1dba578c0b49219902a665c56e0b4a86ea6b08779902b1a5d`) running
`sftpd.escript`: Erlang/OTP 29 **ssh 6.0.8** `ssh:daemon` with the `ssh_sftpd` subsystem, an SSH stack written from
scratch in Erlang (not OpenSSH, libssh or wolfSSH). **SFTP only**: shell and exec are disabled, so there is no SCP.

The script generates RSA 2048 and ECDSA P-256 host keys at every start (never stored). Env: `SFTP_USER` (default
`test`), `SFTP_PASS` (default `secret`, test value), `SFTP_ROOT` (default `/srv/sftp`, the client sees it as `/`),
`PORT` (default 2222), `AUTH_METHODS` (default `password,keyboard-interactive`; `publickey` needs
`/keys/authorized_keys` mounted).

## Run

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-erlssh -v "<repo>/docker/erlang-ssh/sftpd.escript:/sftpd.escript:ro" \
      -p 127.0.0.1:<P>:2222 erlang:29.1.3-alpine escript /sftpd.escript
    MSYS_NO_PATHCONV=1 docker exec <id>-erlssh sh -c 'echo hello from erlang > /srv/sftp/hello.txt'

Ready in ~2 s (log: `erlang ssh 6.0.8 (OTP 29) SFTP daemon on 2222, root /srv/sftp`). Clean up with
`docker rm -fv <id>-erlssh`.

## Smoke results (2026-12-04, port 39310)

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `curl -k sftp://127.0.0.1:39310/hello.txt -u test:secret` | file, exit 0 |
| Git for Windows curl 8.22 | same with `-u test:wrong` | `(67) Login denied` |
| Git for Windows curl 8.22 | `-T u.txt sftp://…/up.txt` | exit 0 |
| Git for Windows curl 8.22 | `sftp://…/` (directory) | long listing, **blank line after each entry** (see below) |
| WSL curl 8.18 | GET `/up.txt` ; `-Q "rename /up.txt /up2.txt" -l` on `/` | content / `up2.txt`, `hello.txt`, exit 0 |
| both | `scp://…/hello.txt` | **exit 0 with 0 bytes** (exec disabled; see below) |

## Limits and gotchas

- Paths are relative to `SFTP_ROOT`, which the client sees as `/` (no `~` home).
- The server's long names end in a newline, and libssh2 curl adds its own: a directory listing has an empty line
  after every entry in **both** reference curls. Compare the port with that, not with a clean listing.
- SCP against this server (exec disabled): **both reference curls exit 0 with an empty body**. A port that reports an
  error here is stricter than C curl; one that exits 0 matches it.
- Git for Windows curl (libssh2 WinCNG) negotiates with this server without any key-exchange workaround.
