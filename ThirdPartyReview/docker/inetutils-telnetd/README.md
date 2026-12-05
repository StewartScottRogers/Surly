# curlreview/inetutils-telnetd:1

GNU inetutils telnetd 2.6 (`inetutils-telnetd=2:2.6-3+deb13u3`, Debian trixie, digest-pinned base) started per
connection by `inetutils-inetd` on port 23. Unlike BusyBox telnetd (`curlreview/telnetd:1`) it negotiates TTYPE,
XDISPLOC and NEW-ENVIRON, so curl's `-t` options have a visible effect.

Modes (env `MODE`):
- `showenv` (default): no login. `showenv.sh` prints `TERM=`, `DISPLAY=`, `USER(arg)=` (the NEW-ENVIRON `USER`,
  passed as `%U`) and every other accepted variable as `env: NAME=value`, then `hello.txt`, then echoes each input
  line as `echo: <line>` until `exit`.
- `login`: real `/bin/login`, user `test` / `test`, `~/hello.txt` = "hello from inetutils-telnetd". A NEW-ENVIRON
  `USER` pre-fills the user name, so login asks only for the password.

`ACCEPT_ENV` (default `USER FOO LANG DISPLAY`): Debian's CVE-2026-24061 fix (deb13u3) drops **every** NEW-ENVIRON
variable unless telnetd is started with `--accept-env=NAME`; the entrypoint adds one per name.

Build: `docker build -t curlreview/inetutils-telnetd:1 .`

Run: `docker run -d --name <id>-telnet -p 127.0.0.1:<P>:23 curlreview/inetutils-telnetd:1` (add `-e MODE=login`).

Smoke (2026-12-02, both reference curls; `t.txt` = `ping\nexit\n`):

    curl -sS --max-time 8 telnet://127.0.0.1:<P> -T t.txt
      -> TERM=network, DISPLAY=<unset>, USER(arg)=<unset>, hello from inetutils-telnetd, echo: ping
    curl -sS --max-time 8 -t TTYPE=vt220 -t XDISPLOC=myhost:0 -t NEW_ENV=USER,alice -t NEW_ENV=FOO,bar \
         -t NEW_ENV=BAR,dropped telnet://127.0.0.1:<P> -T t.txt
      -> TERM=vt220, DISPLAY=myhost:0, USER(arg)=alice, env: USER=alice, env: FOO=bar (BAR not accepted)
    MODE=login: (sleep 2; echo test; sleep 2; echo 'echo TERM=$TERM USER=$USER'; sleep 1; echo exit) |
         curl -sS -t TTYPE=vt100 -t NEW_ENV=USER,test telnet://127.0.0.1:<P> -T -
      -> no "login:" prompt, "Password:", then TERM=vt100 USER=test

Gotchas:
- curl's syntax is `-t NEW_ENV=name,value` (comma). `NEW_ENV=USER=bob` is sent as a variable *named* `USER=bob`
  with no value (seen in telnetd's debug log: `VAR "USER=bob"`).
- Without `TTYPE`, both reference curls send no terminal type and telnetd uses `network`.
- Server-side option trace: edit the wrapper to add `--debug=options,report`; the log goes to
  `/run/telnet/debug.<pid>` inside the container.
- Login mode needs paced input (login flushes type-ahead), as with BusyBox telnetd.
