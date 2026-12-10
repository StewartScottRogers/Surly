# Dropbear 2025.88 — `hectorm/dropbear:v39`

Pulled image (🟢, `hectorm/dropbear@sha256:b7115a7779b0989f40e0b5d4e3cc2153b73f2af25c4eaff174b39534f0225044`):
**Dropbear v2025.88** with OpenSSH's `sftp-server` and a minimal busybox (only `ash awk cat chmod chown id md5sum
mkdir mkpasswd sh sha1sum sha256sum`). A small embedded-style SSH server, another non-OpenSSH stack for SFTP.

The image's `/bin/init` makes host keys (RSA, ECDSA, Ed25519) at first start and creates users from
`DROPBEAR_USER*` variables: `USER:plain|encrypted:PASSWORD:UID:GID`. Default command: `-F -E -m -w -j -k -p :2222`
(root login refused, no port forwarding).

## Run

    docker run -d --name <id>-dropbear -e DROPBEAR_USER1=test:plain:secret:1000:1000 \
      -p 127.0.0.1:<P>:2222 hectorm/dropbear:v39
    curl -k -T hd.txt sftp://127.0.0.1:<P>/~/hd.txt -u test:secret     # put a test file in (no echo in the image)

Ready in ~2 s. Clean up with `docker rm -fv <id>-dropbear`.

## Smoke results (2026-12-04, port 39330)

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `-T hd.txt sftp://127.0.0.1:39330/~/hd.txt -u test:secret`, then GET | exit 0, `hello from dropbear` |
| Git for Windows curl 8.22 | `sftp://…/~/hello.txt -u test:wrong` | `(67) Authentication failure` |
| Git for Windows curl 8.22 | `sftp://…/~/` / with `-l` | long listing / names, exit 0 |
| Git for Windows curl 8.22 | `sftp://…/~/nosuch` | `(78) Could not open remote file for reading: No such file or directory` |
| WSL curl 8.18 | `sftp://…/~/hello.txt` | exit 0 |
| both | `scp://…/~/hd.txt`, `scp://…/home/test/hd.txt` (download) | `(78) Failed to recv file` |
| WSL curl 8.18 | `-T /etc/hostname scp://…/~/up.txt` | exit 0, but the file is created as **`'up.txt'`** (quotes in the name) |
| Git for Windows curl 8.22 | `-T hd.txt scp://…/home/test/scp2.txt` | `(25) failed to send file` |

## Limits

- **SFTP only.** SCP does not work with this image (download 78, upload 25 or a wrongly named file); the image's
  stripped busybox shell is the likely cause. Use the OpenSSH images for SCP.
- Git for Windows curl (libssh2 WinCNG) negotiates with Dropbear 2025.88 without any key-exchange workaround.
- No `echo`, `ls`, `rm` in the container: put files in and inspect them over SFTP, or with `docker cp`.
- The user's home is `/home/<user>`; `~/` URLs work.
