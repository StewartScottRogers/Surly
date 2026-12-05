# Native ConnectRPC server (Connect JSON + proto, gRPC, gRPC-Web, reflection v1, health) from
# connectrpc/examples-go cmd/demoserver at a pinned commit. Apache-2.0.
FROM golang:1.27.4-alpine3.24 AS build
ARG EXAMPLES_SHA=3fcc92581590fb69e4ad9aaf5d590d155df0d7fc
RUN apk add --no-cache git
WORKDIR /src
RUN git init -q . && git remote add origin https://github.com/connectrpc/examples-go.git \
 && git fetch -q --depth 1 origin "$EXAMPLES_SHA" && git checkout -q FETCH_HEAD
RUN CGO_ENABLED=0 go build -trimpath -o /demoserver ./cmd/demoserver

FROM alpine:3.24.4
COPY --from=build /demoserver /usr/local/bin/demoserver
ENV PORT=8080
EXPOSE 8080
USER 65534
ENTRYPOINT ["/usr/local/bin/demoserver"]
CMD ["--server-stream-delay=200ms"]
