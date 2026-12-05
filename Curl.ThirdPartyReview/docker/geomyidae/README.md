# curlreview/geomyidae:1

geomyidae v0.99 (bitreich.org, commit `a50f344d50d28b2f60634b71ec5a68512a96baaa`, built from source) with libtls
(libretls, Alpine 3.20.9 digest-pinned): a second gopher stack (besides `curlreview/gopher:1`) and **native gophers**
(no HAProxy in front). One port serves both: geomyidae looks at the first byte and starts TLS when it sees a handshake.
The Alpine package has no TLS, hence the source build.

Content (`gopher/`): `index.gph` menu (types i, 0, 1, 7, h), `hello.txt` = "hello from geomyidae", `sub/file.txt`,
`env.cgi` (prints `search=` / `arguments=` / `host= port=` / `tls=` back; `tls=on` over gophers).

Env: `HOST` (name written in menus and the certificate; default `localhost`), `GPORT` (port written in menus; set it to
the published host port). The self-signed certificate and key are made at every start, never stored.

Build: `docker build -t curlreview/geomyidae:1 .` (needs outbound `git://` port 9418 to bitreich.org)

Run: `docker run -d --name <id>-geomyidae -e GPORT=<P> -p 127.0.0.1:<P>:70 curlreview/geomyidae:1`

Smoke (2026-12-02, Git for Windows curl 8.22 and WSL curl 8.18, identical output):

    curl -sS gopher://127.0.0.1:<P>/                       -> menu, ends with "."
    curl -sS gopher://127.0.0.1:<P>/0/hello.txt            -> hello from geomyidae
    curl -sS "gopher://127.0.0.1:<P>/7/env.cgi%09hello%20world" -> search=hello world ... tls=<unset>
    curl -sS -k gophers://127.0.0.1:<P>/0/hello.txt        -> hello from geomyidae
    curl -sS -k gophers://127.0.0.1:<P>/0/env.cgi          -> ... tls=on
    curl -sS gophers://127.0.0.1:<P>/0/hello.txt (no -k)   -> (60) SEC_E_UNTRUSTED_ROOT (Git for Windows)

Gotchas:
- Menus list the host and port from `HOST`/`GPORT`, not the address the client used.
- The first menu line is type `i` with selector `Err` (geomyidae's convention for info lines).
- For a trusted chain, mount `-v <dir>:/tls:ro` holding `key.pem` and `cert.pem` (e.g. from
  `docker/gen-test-certs.sh`); the entrypoint then skips the self-signed pair.
