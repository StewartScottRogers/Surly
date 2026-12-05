# foxcpp/maddy:0.9.8

`maddy.conf`: submission on 587 (cleartext AUTH PLAIN allowed, STARTTLS offered) and 465 (implicit TLS), IMAP on 143
to read delivered mail back, local delivery. `cert.pem` / `key.pem` are self-signed. State lives in the anonymous /data volume.

```
docker run -d --name <id>-maddy -p 127.0.0.1:<sub>:587 -p 127.0.0.1:<subs>:465 -p 127.0.0.1:<imap>:143 \
  -v <this dir>:/cfg:ro foxcpp/maddy:0.9.8 -config /cfg/maddy.conf run
docker exec <id>-maddy /bin/maddy -config /cfg/maddy.conf creds create -p secret alice@test.local
docker exec <id>-maddy /bin/maddy -config /cfg/maddy.conf imap-acct create alice@test.local
# repeat both for the UTF-8 mailbox jörg@test.local
```

Smoke: `smoke-send.sh` in WSL (ports 39387/39343/39365 are hard-coded; edit them). Use WSL/Linux curl for the UTF-8
recipient: Git for Windows curl run from Git Bash sends `jörg` in the ANSI code page and maddy answers 501.

EHLO advertises: PIPELINING 8BITMIME ENHANCEDSTATUSCODES CHUNKING STARTTLS AUTH PLAIN SMTPUTF8 SIZE 10485760 LIMITS.
BINARYMIME is NOT advertised (no config option found in 0.9.8).
