# curlreview/impacket-smb:1

Impacket 0.13.1 `smbserver.py` on `python:3.12.16-slim` (digest-pinned): a second SMB1 server (besides Samba).
Share `SHARE` = `/srv/share` (`hello.txt` = "hello from impacket", writable `upload/`), user `test` / `test`.

**Patched at build time** (`patch_basic_auth.py`): stock impacket accepts *any* user and password on the SMB1
standard-security session setup, which is the path curl uses (24-byte LM/NT responses). The patch checks the NTLMv1
(or NTLMv2) response against the configured credentials and answers STATUS_LOGON_FAILURE otherwise. The build fails
if the upstream code no longer matches.

Build: `docker build -t curlreview/impacket-smb:1 .`

Run: `docker run -d --name <id>-smb -p 127.0.0.1:<P>:445 curlreview/impacket-smb:1`
(other args: `MSYS_NO_PATHCONV=1 docker run ... curlreview/impacket-smb:1 SHARE /srv/share -username test -password test [-smb2support] [-debug]`)

Smoke (2026-12-02, WSL curl 8.18 only; Git for Windows curl has no SMB):

    wsl -e sh -c 'curl -sS -u test:test smb://127.0.0.1:<P>/SHARE/hello.txt'               -> hello from impacket
    wsl -e sh -c 'curl -sS -u test:test -T up.txt smb://127.0.0.1:<P>/SHARE/upload/up.txt' -> rc 0, file readable back
    -u test:wrong / -u other:test                                                          -> curl: (67) Login denied
    -u TEST:test, -u WORKGROUP/test:test                                                   -> hello from impacket
    missing file                                                                           -> curl: (78) Remote file not found

Gotchas:
- In Git Bash, pass `MSYS_NO_PATHCONV=1` when giving the share path as an argument; otherwise it becomes
  `C:/Program Files/Git/srv/share` and every download is `(78) Remote file not found`.
- `-smb2support` is *not* a negative case for curl: curl offers only `NT LM 0.12`, impacket logs
  "SMB2 not supported, fallbacking" and serves SMB1 normally.
- User names are case-insensitive; the domain is ignored for NTLMv1.
- `wsl curl` exit code 67 comes back as 127 (`Wsl/WSL_E_USER_NOT_FOUND`); read it with `wsl -e sh -c 'curl ...; echo rc=$?'`.
