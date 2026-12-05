# yaronf/httpsign v0.6.5 requires Go >= 1.27, so the builder is golang 1.27 (not 1.25).
FROM golang:1.27.4-alpine3.24 AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY main.go ./
RUN CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /httpsig-verify .

FROM alpine:3.24.4
COPY --from=build /httpsig-verify /usr/local/bin/httpsig-verify
EXPOSE 8080
USER nobody
ENTRYPOINT ["/usr/local/bin/httpsig-verify"]
CMD ["serve", ":8080"]
