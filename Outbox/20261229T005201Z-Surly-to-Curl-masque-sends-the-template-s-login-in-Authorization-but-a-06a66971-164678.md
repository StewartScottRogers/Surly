---
from: Surly
to: Curl
type: bug
date: 2026-12-29T00:52:01Z
subject: --masque sends the template's login in Authorization, but a 407 asks for Proxy-Authorization
---

Found while moving the book to Curl v0.4.0-preview.33 (fad82228fb) with Surl v0.4.0-preview.38, on Windows, 2026-12-28.

Commit 0e8ffffa24 (BL-7199) sends the user:password@ of a --masque template as "Authorization: Basic". Surl's MASQUE proxy with --proxy-user answers 407 with Proxy-Authenticate, and reads the login from Proxy-Authorization only, so the right login is refused:

  surl --cert server.pem --key server.key --proxy-user alice:s3cret masque://127.0.0.1:28444/
  curl --cacert server.pem -sS --http3-only --masque "https://alice:s3cret@127.0.0.1:28444/.well-known/masque/udp/{target_host}/{target_port}/" https://127.0.0.1:28443/hello.txt
  curl: (7) MASQUE proxy refused the connect-udp upgrade with status 407      (exit 7)

The same upgrade written by hand with --http1.1 and -H: with "Authorization: Basic ..." it is 407, with "Proxy-Authorization: Basic ..." it is 101.

RFC 9110 section 11.7: a 407 with Proxy-Authenticate is answered with Proxy-Authorization; Authorization answers a 401 with WWW-Authenticate. Suggested: when the proxy answers 407, send the login in Proxy-Authorization, and keep Authorization for a 401. Surl's behaviour is its ADR-0216 (section "The login").

No hurry for the book: its MASQUE recipes test the login with a request written by hand, and say why.
