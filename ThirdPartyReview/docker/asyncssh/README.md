# curlreview/asyncssh:1

asyncssh 2.24.2 on `python:3.12.16-slim` (digest-pinned): a third SSH stack (besides OpenSSH and SFTPGo) serving
SFTP and SCP from `/srv/sftp` (chroot-like; `hello.txt` = "hello from asyncssh", writable `upload/`).

| User | Auth |
|---|---|
| `test` / `test` | password, or any key in `/keys/authorized_keys` |
| `kbd1` / `test` | keyboard-interactive, one prompt (`Password: `) |
| `kbd2` / `test`, `1234` | keyboard-interactive, one round with two prompts (`Password: `, `PIN: `) |
| `key` | public key only (`/keys/authorized_keys`) |

Env: `HOSTKEY=ed25519|ecdsa|rsa` (default ed25519; generated at every start, never stored), `SIGALGS` / `KEXALGS`
(comma lists), `BANNER` (auth banner text). The log prints `hostpubsha256=` and `hostpubmd5=` for the live key.

Build: `docker build -t curlreview/asyncssh:1 .`

Run (client keys made in a scratch folder with `ssh-keygen -t rsa -b 3072 -m PEM -N '' -f id_rsa`; copy the `.pub`
into `<keys>/authorized_keys`; never commit them):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-asyncssh -e HOSTKEY=rsa -p 127.0.0.1:<P>:22 -v "<keys>:/keys:ro" curlreview/asyncssh:1
    H=$(docker logs <id>-asyncssh 2>/dev/null | sed -n 's/hostpubsha256=//p')

Smoke (2026-12-02, both reference curls, HOSTKEY=rsa):

    curl -sS -u test:test --hostpubsha256 $H sftp://127.0.0.1:<P>/hello.txt   -> hello from asyncssh
    curl -sS -u test:test --hostpubsha256 $H scp://127.0.0.1:<P>/hello.txt    -> hello from asyncssh
    curl -sS -u kbd1:test ... sftp://...                                       -> hello from asyncssh
    curl -sS -u kbd2:test ... sftp://...                                       -> curl: (67) Login denied
    curl -sS -u test:wrong ... (from a folder with no ./id_rsa)                -> curl: (67) Login denied
    curl -sS -u key: --key id_rsa --pubkey id_rsa.pub ... scp://...            -> hello from asyncssh
    curl -sS -u test:test ... -T file sftp://.../upload/a.txt and scp://...    -> rc 0, file listed
    curl -sS -u test:test --hostpubmd5 <md5> sftp://.../upload/                -> directory listing
    wrong --hostpubsha256                                                      -> curl: (60) ... mismatch sha256 fingerprint

Gotchas:
- Git for Windows curl (libssh2/WinCNG) only works with `HOSTKEY=rsa`; ed25519 and ecdsa give
  `(2) Failure establishing ssh session: -5, Unable to exchange encryption keys`. WSL curl works with all three.
- Git for Windows curl needs a PEM (`-m PEM`) RSA client key; an OpenSSH-format key gives `(67) Login denied`.
- `kbd2` (two prompts in one round) is refused by both reference curls: libssh2 answers only one-prompt rounds.
- asyncssh's full default server-sig-algs list makes WSL libssh2 1.11.1 abort (`double free or corruption`,
  `free(): invalid pointer`; exit 6/11) as soon as it tries public-key auth. The image therefore defaults `SIGALGS` to
  `rsa-sha2-256,rsa-sha2-512,ssh-rsa,ssh-ed25519,ecdsa-sha2-nistp256`; `-e SIGALGS=` restores asyncssh's default
  list (a client-robustness case).
- curl tries `./id_rsa` (Git for Windows) or `~/.ssh/id_rsa` before the password, and `test` accepts keys: run
  wrong-password checks from a folder without `id_rsa`.
- `wsl curl` exit code 67 comes back as 127 plus `Wsl/WSL_E_USER_NOT_FOUND` (wsl.exe maps it). Read the real code with
  `wsl -e sh -c 'curl ...; echo rc=$?'`.
