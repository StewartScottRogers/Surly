# curlreview/caddy-webbotauth:1 - Caddy v2.11.9 plus the cloudflare/web-bot-auth Caddy plugin (examples/caddy-plugin,
# commit 6762be2): verifies ed25519 RFC 9421 HTTP message signatures with the web-bot-auth profile (tag="web-bot-auth";
# created, expires and keyid required; @authority covered; keyid = JWK SHA-256 thumbprint; keys loaded at start from
# <directory_base>/.well-known/http-message-signatures-directory).
FROM golang:1.27.4-alpine3.24 AS build
RUN apk add --no-cache git
RUN git clone https://github.com/cloudflare/web-bot-auth /wba && cd /wba \
 && git checkout 6762be269d528d9342c6bdd12667fe967c10f8ae
# xcaddy v0.4.7 and the plugin's own go.mod both pull quic-go v0.65 / go.step.sm/crypto v0.92 / go-jose v4.1.9, which
# Caddy v2.11.9 does not compile with (h3qlog.DefaultConnectionTracer, jose Audience). So the Caddy main is built
# inside the plugin's module with those three downgraded to the versions Caddy v2.11.9's go.mod names.
WORKDIR /wba/examples/caddy-plugin
COPY main.go cmd/caddy/main.go
RUN go get github.com/quic-go/quic-go@v0.63.0 go.step.sm/crypto@v0.91.0 github.com/go-jose/go-jose/v4@v4.1.6 \
 && go mod tidy && grep -E "caddyserver/caddy/v2 |quic-go/quic-go |go.step.sm/crypto |go-jose/v4 " go.mod \
 && CGO_ENABLED=0 go build -trimpath -ldflags "-s -w" -o /out/caddy ./cmd/caddy \
 && /out/caddy list-modules | grep -i httpsig

FROM caddy:2.11.9-alpine
COPY --from=build /out/caddy /usr/bin/caddy
COPY Caddyfile /etc/caddy/Caddyfile
COPY directory.json /srv/dir/.well-known/http-message-signatures-directory
