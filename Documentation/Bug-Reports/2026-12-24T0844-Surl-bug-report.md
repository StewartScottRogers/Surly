<!-- Copyright (c) 2026 Stewart Rogers. -->
# Surl bug report: seven faults found writing recipes for thinly covered protocols

From the Surly book, 2026-12-24, against Surl **v0.4.0-preview.32** and Curl v0.4.0-preview.31, on Windows 11. Each was run again before it was written here. In 1, 2 and 3 the help and the program disagree; either may be the one to change.

| # | What | Severity |
|---|---|---|
| 1 | The `uploads` store the help describes does not exist | Medium |
| 2 | The help's `drop` rule for cutting an event stream is refused | Medium |
| 3 | A wrong MASQUE login gets 407; the help says 403 | Low |
| 4 | OpenID discovery leaves out `refresh_token` | Low |
| 5 | `StoreChangedEvent.ExchangeId` is null after a CoAP write | Low |
| 6 | A listed forwarding name does nothing unless its address is listed too, and the help does not say so | Medium |
| 7 | A WireGuard peer starts with no client configured | Low |

One more may be Surl's: HTTP/3 through `masque://` fails about half the time when curl checks the certificate. It is number 2 in the Curl report of the same time.

## 1. No `uploads` store

`surl --aihelp http` says an `uploads` store is held whenever `--resumable-uploads` is on.

```
surl --seed 'uploads:seed_upload' --allow-uploads --allow-anonymous --resumable-uploads http://127.0.0.1:18470/
```

Expected: the server starts, or the message is about the item's fields. Actual: `no store named 'uploads'`. The control endpoint gives the same answer.

## 2. A `drop` rule for an event stream

`surl --aihelp http`: "A `drop` fault rule with `after-bytes`, scoped to the stream's path at the command stage, cuts a response in the middle of the stream".

```
surl --sse /orders=ev.txt --fault "drop;stage=command;path=/orders;after-bytes=300;times=1" http://127.0.0.1:18140/
surl: option --fault: key after-bytes cannot be given with stage=command
surl --sse /orders=ev.txt --fault "drop;path=/orders;after-bytes=300;times=1" http://127.0.0.1:18140/
surl: option --fault: key path cannot be given at stage accept
```

So a drop part way through cannot be limited to one path. The rule would be useful; without a path it works, and the book uses that.

## 3. A wrong MASQUE login

`surl --aihelp masque`: "with an account a request without a login is refused `407`, and a wrong one `403`".

```
surl --proxy-user alice:s3cret --self-signed masque://127.0.0.1:18621/ &
curl -s -k --http1.1 --max-time 6 -o /dev/null -w "%{response_code}\n" -H "Connection: Upgrade" -H "Upgrade: connect-udp" -H "Capsule-Protocol: ?1" -H "Proxy-Authorization: Basic YWxpY2U6bm9wZQ==" https://127.0.0.1:18621/.well-known/masque/udp/127.0.0.1/9/
```

Expected 403, actual 407. The right password gets 101. This is the HTTP/1.1 upgrade form; the HTTP/3 form was not tried, since this curl sends no login with `--masque`.

## 4. Discovery and `refresh_token`

```
surl --self-signed --oauth2-client app:s3cret --oauth2-public-client phone --oauth2-redirect-uri phone=http://127.0.0.1:18999/callback --user ann:pw https://127.0.0.1:18443/ &
curl -sk https://127.0.0.1:18443/.well-known/openid-configuration
```

`grant_types_supported` does not list `refresh_token`, although the token endpoint issues refresh tokens and accepts them. A client that reads discovery first will not try to refresh.

## 5. `StoreChangedEvent.ExchangeId` after a CoAP write

With `Surl.Api`, `RecordExchanges`, `AllowUploads` and `AllowAnonymous` on, a `PUT` of an existing file to `http://` records a `StoreChangedEvent` with `ExchangeId = 1`. The same `PUT` to `coap://` records one with `ExchangeId` null, while its `ExchangeStartedEvent` has `ExchangeId = 1`. Expected: the same number in both, so a test can tie a change to the request that made it.

## 6. `--tcp-forwarding-destination` with a name

`0xc0000201` and `0xffffffff` are names to surl's list, and every system resolves them, with no lookup, to 192.0.2.1 and 255.255.255.255. Only the second one's address is listed:

```
ssh-keygen -q -t rsa -b 3072 -N "" -f jump_key
surl --hostkey jump_key --authorized-keys alice:jump_key.pub --allow-tcp-forwarding --tcp-forwarding-destination 0xc0000201:80 --tcp-forwarding-destination 0xffffffff:80 --tcp-forwarding-destination 255.255.255.255:80 -v --log-file by-name.log sftp://127.0.0.1:28801/ &
ssh -n -F none -i jump_key -o IdentitiesOnly=yes -o BatchMode=yes -o UserKnownHostsFile=kh -p 28801 -W 0xc0000201:80 alice@127.0.0.1
ssh -n -F none -i jump_key -o IdentitiesOnly=yes -o BatchMode=yes -o UserKnownHostsFile=kh -p 28801 -W 0xffffffff:80 alice@127.0.0.1
```

(`kh` holds the server's key.) The log:

```
SSH direct-tcpip to 0xc0000201:80 failed: NotAllowed
SSH direct-tcpip to 0xffffffff:80 failed: Unreachable
```

The first was never tried, although it is on the list: the address a name resolves to is checked against the list as well. The client is told "connect failed" (reason code 2) both times, so only the log shows the difference.

The start warning says the opposite: "a logged-in SSH client may also open TCP connections to 0xc0000201:80". `surl --aihelp ssh` gives `db.test:5432` as an example and says nothing of the address.

Expected: a listed name is enough; or, if the second check is meant (it does guard against a name that changes its address), the help says so and the start warns about a name listed without an address.

## 7. WireGuard with no client

```
surl wireguard://127.0.0.1:18571/
```

It starts and keeps running, with no client key configured, so no client can ever connect. Expected: exit 2 naming the missing option, as other listeners do for a setup that cannot serve anybody, or a warning. The recipe's writer saw the same in `Surl.Api` with an empty `WireGuardPeers`.
