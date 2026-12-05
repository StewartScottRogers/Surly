# linuxserver/openssh-server:10.3_p1-r2-ls244 (config only, image is pulled)

`custom-cont-init.d/10-wincng-kex.sh` re-enables the DH group KEX. OpenSSH 10 turns finite-field DH off by default, and
Git for Windows curl uses libssh2 with the WinCNG backend (no curve25519/ECDH), so without it every connection fails
with `curl: (2) Failure establishing ssh session: -5, Unable to exchange encryption keys`.

    ssh-keygen -q -t rsa -b 2048 -m PEM -N "" -f id_rsa
    docker run -d --name ssh -p 127.0.0.1:<P>:2222 -v <this folder>/custom-cont-init.d:/custom-cont-init.d:ro \
      -e PUID=1000 -e PGID=1000 -e USER_NAME=test -e USER_PASSWORD=test -e PASSWORD_ACCESS=true \
      -e "PUBLIC_KEY=$(cat id_rsa.pub)" linuxserver/openssh-server:10.3_p1-r2-ls244

Wait ~8 s. Writable dir: `/config` (= home of `test`).

Smoke:

    curl -k -u test:test -T f sftp://127.0.0.1:<P>/config/f                                   -> exit 0
    curl -k -u test: --key id_rsa --pubkey id_rsa.pub scp://127.0.0.1:<P>/config/f           -> file content
    curl -k -u test:bad sftp://127.0.0.1:<P>/config/   (run from a dir with no id_rsa)        -> curl: (67) Login denied

Note: libssh2 1.10 (Debian bookworm curl 7.88) public-key login fails (exit 67) because it signs with ssh-rsa/SHA-1,
which OpenSSH 10 refuses; password login works. libssh2 1.11 (Git for Windows curl) key login works.
