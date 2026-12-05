# atmoz/sftp:alpine@sha256:c5fb9e4beb8b7054a4c0b65c5e11df47cc20da95ad6002e88aecff62bab06372 (config only)

The image has no versioned tags (only rolling `alpine` / `debian`, `latest` is from 2024-07), so pin by digest.
`sftp.d/10-wincng-kex.sh` re-enables the DH group KEX for Git for Windows curl (libssh2 + WinCNG); without it:
`curl: (2) ... Unable to exchange encryption keys`.

    docker run -d --name sftp -p 127.0.0.1:<P>:22 -v <this folder>/sftp.d:/etc/sftp.d:ro \
      atmoz/sftp:alpine@sha256:c5fb9e4beb8b7054a4c0b65c5e11df47cc20da95ad6002e88aecff62bab06372 test:test:1001::upload

Smoke:

    curl -k -u test:test -T f sftp://127.0.0.1:<P>/upload/f   -> exit 0
    curl -k -u test:test sftp://127.0.0.1:<P>/upload/f        -> file content
    curl -k -u test:bad sftp://127.0.0.1:<P>/upload/          -> curl: (67) Login denied

SFTP only (chroot + internal-sftp): scp does not work here; use openssh-server for scp.
