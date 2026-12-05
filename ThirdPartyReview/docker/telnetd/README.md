# curlreview/telnetd:1

BusyBox telnetd (alpine 3.20, package busybox-extras; the base busybox has no telnetd) on port 23.
User `test` / `test`, file `/home/test/hello.txt` ("hello from telnetd").

Build: `docker build -t curlreview/telnetd:1 .`

Run (login session): `docker run -d --name telnetd -p 127.0.0.1:<P>:23 curlreview/telnetd:1`

Run (no login, straight to /bin/sh; deterministic for `-T file`):
`docker run -d --name telnetd -p 127.0.0.1:<P>:23 curlreview/telnetd:1 telnetd -F -p 23 -l /bin/sh`

Smoke:
- No-login mode: `printf 'cat /home/test/hello.txt\nexit\n' > t.txt; curl telnet://127.0.0.1:<P> -T t.txt` -> `hello from telnetd`
- Login mode (input must be paced, because `login` flushes type-ahead):
  `(sleep 1; echo test; sleep 1; echo test; sleep 1; echo 'cat hello.txt'; sleep 1; echo exit) | curl telnet://host:23 -T -`
  -> `hello from telnetd`

Note: in login mode a whole file sent at once (`-T file`) loses the password, so no shell runs.
