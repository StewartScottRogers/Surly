# Go SignalR server: github.com/philippseith/signalr v0.11.0 (commit 4e9d5e18), hub in main.go.
FROM golang:1.27.4-alpine3.24 AS build
WORKDIR /src
COPY main.go .
RUN go mod init signalrgo && go get github.com/philippseith/signalr@v0.11.0 github.com/go-kit/log \
 && go mod tidy && CGO_ENABLED=0 go build -o /signalr-go . && grep 'philippseith/signalr ' go.mod
FROM alpine:3.24.4
COPY --from=build /signalr-go /signalr-go
EXPOSE 8080
ENTRYPOINT ["/signalr-go"]
