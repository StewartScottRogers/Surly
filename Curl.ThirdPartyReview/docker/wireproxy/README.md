# curlreview/wireproxy:1

Userspace WireGuard peer from `windtf/wireproxy` v1.1.3 (`31a9a34`), built on `golang:1.26.11-alpine3.24`, runtime
`alpine:3.24.4` plus `wg` (wireguard-tools-wg) for key generation. No `NET_ADMIN`, no `/dev/net/tun`. For the
port's `--wireguard` option.

Two configs are baked in; keys come only from the environment (no key is in the image or this folder):

- `server.conf` (default CMD): WireGuard on udp/51820 as `10.66.0.1`, accepts one peer `10.66.0.2/32`, and a
  `TCPServerTunnel` that forwards `10.66.0.1:80` inside the tunnel to `$HTTP_TARGET`.
  Env: `WG_PRIVATE_KEY`, `WG_PEER_PUBLIC_KEY` (the client's), `HTTP_TARGET` (host:port).
- `client.conf` (`-c /etc/wireproxy/client.conf`): a second wireproxy as `10.66.0.2` that dials `wg-server:51820`
  (give the server that network alias; wireproxy resolves `Endpoint` at start and takes no `$VAR` there), with
  `TCPClientTunnel` 0.0.0.0:8080 -> 10.66.0.1:80 and an HTTP proxy on 0.0.0.0:8081.
  Env: `WG_PRIVATE_KEY`, `WG_PEER_PUBLIC_KEY` (the server's).

Build: `docker build -t curlreview/wireproxy:1 .`

## Smoke (Git Bash, `export MSYS_NO_PATHCONV=1`)

```
I=curlreview/wireproxy:1
SK=$(docker run --rm --entrypoint wg $I genkey); SP=$(echo $SK | docker run --rm -i --entrypoint wg $I pubkey)
CK=$(docker run --rm --entrypoint wg $I genkey); CP=$(echo $CK | docker run --rm -i --entrypoint wg $I pubkey)
docker network create h4-wg
docker run -d --name h4-wg-http --network h4-wg caddy:2.11.9-alpine caddy respond --listen :80 --body "hello through wireguard"
docker run -d --name h4-wg-server --network h4-wg --network-alias wg-server -p 127.0.0.1:39620:51820/udp \
  -e WG_PRIVATE_KEY=$SK -e WG_PEER_PUBLIC_KEY=$CP -e HTTP_TARGET=h4-wg-http:80 $I
docker run -d --name h4-wg-client --network h4-wg -p 127.0.0.1:39621:8080 -p 127.0.0.1:39622:8081 \
  -e WG_PRIVATE_KEY=$CK -e WG_PEER_PUBLIC_KEY=$SP $I -c /etc/wireproxy/client.conf
"/c/Program Files/Git/ucrt64/bin/curl.exe" -sS -i http://127.0.0.1:39621/x
"/c/Program Files/Git/ucrt64/bin/curl.exe" -sS -i -x http://127.0.0.1:39622 http://10.66.0.1/y
wsl curl -sS http://127.0.0.1:39621/wsl
```

Result (2026-12-02): all three return `200` with body `hello through wireguard` (Server: Caddy); the server log
shows `Received handshake initiation` / `Sending handshake response`.

Host UDP check: a client container whose `Endpoint` was `host.docker.internal:39620` (a copy of `client.conf`
mounted with `-c`) also got the 200, so the published udp/39620 carries WireGuard.

Clean-up: `docker rm -fv h4-wg-client h4-wg-server h4-wg-http; docker network rm h4-wg`.

## Using it with the port

The port is the client peer: private key `$CK`, address `10.66.0.2/32`, peer public key `$SP`, endpoint
`127.0.0.1:39620`, allowed IPs `10.66.0.1/32`; then fetch `http://10.66.0.1/`. Stop `h4-wg-client` first (both
would use the same peer key), or add a second `[Peer]` to a copy of `server.conf`.

## Gotchas and limits

- The server peer accepts exactly one client key and only `10.66.0.2/32`; packets from any other inner address are
  dropped.
- wireproxy is gVisor netstack + wireguard-go on both ends here. Only wireproxy was used as the client (no kernel
  WireGuard or `wg-quick` test).
- `$VAR` substitution works only where wireproxy calls its `parseString` (keys, Target, BindAddress, AllowedIPs),
  not `Endpoint` or `ListenPort`.
