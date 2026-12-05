# curlreview/gopher:1

Gophernicus 3.1.1 (Debian bookworm) behind socat on port 70 (gophernicus runs as nobody; it refuses root).
Content in `/srv/gopher`: root gophermap (info line, `0` link to /hello.txt, `1` link to /docs), `/hello.txt`
("hello from gophernicus"), `/docs/readme.txt`.

Env `GOPHER_HOST` / `GOPHER_PORT`: host and port written into menus; set them to the published address.

Build: `docker build -t curlreview/gopher:1 .`

Run: `docker run -d --name gopher -p 127.0.0.1:<P>:70 -e GOPHER_HOST=127.0.0.1 -e GOPHER_PORT=<P> curlreview/gopher:1`

Smoke:

    curl gopher://127.0.0.1:<P>/             -> menu incl. "0Hello text<TAB>/hello.txt<TAB>127.0.0.1<TAB><P>"
    curl gopher://127.0.0.1:<P>/0/hello.txt  -> hello from gophernicus
    curl gopher://127.0.0.1:<P>/1/docs       -> directory menu listing readme.txt

No TLS: gophers needs a TLS terminator in front.
