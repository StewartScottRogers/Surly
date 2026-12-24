<!-- Copyright (c) 2026 Stewart Rogers. -->
# Curl bug report: five faults found writing recipes for thinly covered protocols

From the Surly book, 2026-12-24, against Curl **v0.4.0-preview.31** and Surl v0.4.0-preview.32, on Windows 11. Each was run again before it was written here. Linux and macOS were not tried by hand.

| # | What | Severity |
|---|---|---|
| 1 | WebSocket over HTTP/3: the whole message arrives, then curl exits 2 | High: a success is reported as a failure |
| 2 | HTTP/3 through a MASQUE proxy fails about half the time when the certificate is checked | High; the fault may be Surl's |
| 3 | `Curl.Api`: with the `dpop` extension option, `CurlResponse.Headers` is empty | Medium |
| 4 | Compression dictionaries are stored and used over plain `http` | Medium: RFC 9842 forbids it |
| 5 | `--oauth2-pkce` writes the sign-in address to the real stderr although `--stderr` names a file | Low |

## 1. WebSocket over HTTP/3 exits 2 after the whole message

```
mkdir h; echo hello > h/hello.txt
surl --directory h --allow-anonymous --ws-extended-connect h3 --http3 --self-signed ws://127.0.0.1:18601/ https://127.0.0.1:18602/ &
curl -k -sS --ws-extended-connect h3 wss://127.0.0.1:18602/hello.txt
```

Expected: `hello`, exit 0, as over HTTP/1.1 and HTTP/2.

Actual: `hello`, then `curl: (2) The server asked QUIC stream 0 to stop sending, with application error 256.` in 10 of 10 runs, and in 38 of 40 in each of two earlier counts. Error 256 is `H3_NO_ERROR` (0x100), with which a server says it needs no more of the request; RFC 9114 section 4.1 says a client must not discard a complete response because of it.

The book's case checks the message and accepts either exit code until this is fixed.

## 2. HTTP/3 through a MASQUE proxy, with `--cacert`

```
openssl req -x509 -newkey rsa:2048 -nodes -keyout m.key -out m.pem -days 2 -subj /CN=127.0.0.1 -addext "subjectAltName=IP:127.0.0.1"
mkdir site; echo hello > site/hello.txt
surl --cert m.pem --key m.key --http3 --directory site https://127.0.0.1:18561/ &
surl --cert m.pem --key m.key --allow-anonymous masque://127.0.0.1:18562/ &
curl -sS --http3-only --cacert m.pem --masque "https://127.0.0.1:18562/.well-known/masque/udp/{target_host}/{target_port}/" https://127.0.0.1:18561/hello.txt
```

Expected: `hello` every time.

Actual: `curl: (56) QUIC: the datagram channel failed: The client sent the TLS alert UnexpectedMessage.`, or a timeout, in some runs:

| Counted by | `--cacert` | `-k` |
|---|---|---|
| This report | 4 of 8 failed | 0 of 8 |
| The recipe's writer | 11 of 44 | 0 of 40 |
| The recipe's reviewer | 6 of 20 | none |

The only difference is the certificate check, which takes time in the middle of the handshake, so an ordering fault between the tunnelled datagrams and the handshake is likely. That is a guess. The alert is one the client sent, so Curl is the first place to look, but Surl's proxy or server could be putting the messages out of order. The book's recipe uses `-k` and says why.

## 3. `Curl.Api` returns no response headers with `dpop`

```csharp
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    ExtensionOptions = [new("dpop", "client.pem")],
};
CurlResponse response = await client.SendAsync(request, CancellationToken.None);
Console.WriteLine($"{(int)response.StatusCode} {response.Headers.Count()}");
```

Expected: `200 6`, as without `ExtensionOptions` and as console `curl -i --dpop client.pem` shows.

Actual: `200 0`, every time, two runs of each alternating. The status and the body are right. A 401 loses its headers too, so a caller cannot read `WWW-Authenticate` or `DPoP-Nonce`. Other extension options were not tried.

## 4. Compression dictionaries over plain `http`

With `site/template.html` (600 bytes) and `site/pages/monday.html` (637 bytes, much the same text):

```
surl --directory site --compression-dictionary "/template.html;match=/pages/*;id=diner" http://127.0.0.1:18470/ &
curl -s --compression-dictionary d --resolve shop.example:18470:127.0.0.1 -o a -o b -w "%{size_download}\n" http://shop.example:18470/template.html http://shop.example:18470/pages/monday.html
```

Expected: 600 and 637. RFC 9842 section 8: "compression dictionary transport MUST only be used in secure contexts (HTTPS)".

Actual: 600 and 94, twice of two: the dictionary was stored and used. If loopback is meant to be an exception, as it is in browsers, `shop.example` shows this goes beyond it.

## 5. `--oauth2-pkce` and `--stderr`

```
surl --self-signed --oauth2-public-client phone --oauth2-redirect-uri phone=http://127.0.0.1:18999/callback --user ann:pw https://127.0.0.1:18443/ &
curl --stderr log.txt -k -sS -m 8 --oauth2-pkce https://127.0.0.1:18443/oauth2/token --oauth2-authorize-url https://127.0.0.1:18443/oauth2/authorize --oauth2-client-id phone --oauth2-redirect-port 18999 https://127.0.0.1:18443/x
```

Expected: the sign-in address is in `log.txt`, with everything else curl writes to stderr.

Actual: it is on the real stderr, and not in `log.txt`, twice of two. If that is meant, so that a person still sees it, the help should say so.
