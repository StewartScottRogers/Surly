# servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0 (Samba 4.23.8)

Env-only configuration; no files needed.

```
docker run -d --name <id>-smb -p 127.0.0.1:<smb>:445 -e ACCOUNT_alice=alice -e UID_alice=1000 \
  -e SAMBA_GLOBAL_CONFIG_server_SPACE_min_SPACE_protocol=NT1 -e SAMBA_GLOBAL_CONFIG_ntlm_SPACE_auth=yes \
  -e 'SAMBA_VOLUME_CONFIG_share=[share]; path=/shares/share; valid users = alice; guest ok = no; read only = no; browseable = yes' \
  servercontainers/samba:smbd-only-a3.24.1-s4.23.8-r0
docker exec <id>-smb sh -c 'mkdir -p /shares/share; echo hello-smb > /shares/share/hello.txt; chown -R alice /shares/share'
```

Smoke (WSL curl; Git for Windows curl has SMB disabled):

```
curl -u alice:alice smb://127.0.0.1:<smb>/share/hello.txt     # hello-smb
curl -u alice:alice -T f.txt smb://127.0.0.1:<smb>/share/up.txt
```

From Git Bash, prefix `docker exec` with `MSYS_NO_PATHCONV=1` or paths get rewritten.
