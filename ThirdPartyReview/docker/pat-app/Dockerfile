# curlreview/pat-app:1 - cloudflare/pat-app (Go, commit c614c06; no tags) issuer + origin (+ attester): a second Privacy
# Pass implementation, pre-RFC 9578 shapes (directory at /.well-known/token-issuer-directory, padded base64url keys,
# rate-limited token type 3 by default; publicly verifiable Blind RSA type 2 when the request asks for it).
FROM golang:1.27.4-alpine3.24 AS build
RUN apk add --no-cache git
RUN git clone https://github.com/cloudflare/pat-app /src && cd /src \
 && git checkout c614c0624a1df768a05d90d3761fca3b0ea2ae11
WORKDIR /src
# main is broken upstream: a Dependabot bump to circl v1.6.3 removed the blindrsa API that pat-go (2023-03-28) uses, and
# vendor/ is stale. Build with circl v1.3.2 (the version pat-go names); test server only.
RUN rm -rf vendor && go mod edit -require github.com/cloudflare/circl@v1.3.2 && go mod tidy \
 && CGO_ENABLED=0 go build -mod=mod -trimpath -o /out/pat-app ./cmd

FROM alpine:3.24.4
RUN apk add --no-cache openssl
COPY --from=build /out/pat-app /usr/local/bin/pat-app
COPY entrypoint.sh /entrypoint.sh
# Issuer, origin and attester listen on the SAME port numbers inside and outside the container (map P:P): the issuer
# name in the challenge is localhost:$ISSUER_PORT and both the origin (at start) and clients fetch it by that name.
ENV ISSUER_PORT=39870 ORIGIN_PORT=39871 ATTESTER_PORT=39872
ENTRYPOINT ["/bin/sh", "/entrypoint.sh"]
