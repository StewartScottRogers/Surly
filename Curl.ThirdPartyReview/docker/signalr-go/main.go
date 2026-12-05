// Small SignalR hub on github.com/philippseith/signalr v0.11.0 (Go): a second, non-.NET SignalR server.
// Transports: WebSockets (JSON and MessagePack) and Server-Sent Events (JSON). No long polling in this library.
package main

import (
	"context"
	"fmt"
	"log"
	"net/http"
	"os"
	"strings"
	"time"

	kitlog "github.com/go-kit/log"
	"github.com/philippseith/signalr"
)

type chat struct{ signalr.Hub }

func (c *chat) OnConnected(id string)    { c.Groups().AddToGroup("all", id) }
func (c *chat) OnDisconnected(id string) { c.Groups().RemoveFromGroup("all", id) }

// Echo sends "receive" back to the caller only.
func (c *chat) Echo(message string) { c.Clients().Caller().Send("receive", message) }

// Broadcast sends "receive" to every connected client.
func (c *chat) Broadcast(message string) { c.Clients().Group("all").Send("receive", message) }

// Add returns a completion with a result.
func (c *chat) Add(a, b int) int { return a + b }

// Upper returns a string completion.
func (c *chat) Upper(s string) string { return strings.ToUpper(s) }

// Count streams 1..n, one item every 100 ms (StreamInvocation).
func (c *chat) Count(n int) <-chan int {
	r := make(chan int)
	go func() {
		defer close(r)
		for i := 1; i <= n; i++ {
			r <- i
			time.Sleep(100 * time.Millisecond)
		}
	}()
	return r
}

// Fail closes the connection with an error (Close message with allowReconnect=true).
func (c *chat) Fail() { c.Close("closed by Fail()", true) }

func main() {
	addr := os.Getenv("LISTEN")
	if addr == "" {
		addr = "0.0.0.0:8080"
	}
	server, err := signalr.NewServer(context.Background(), signalr.SimpleHubFactory(&chat{}),
		signalr.HTTPTransports(signalr.TransportWebSockets, signalr.TransportServerSentEvents),
		signalr.InsecureSkipVerify(true), // accept any Origin on the WebSocket upgrade
		signalr.KeepAliveInterval(15*time.Second),
		signalr.Logger(kitlog.NewLogfmtLogger(os.Stdout), false))
	if err != nil {
		log.Fatal(err)
	}
	router := http.NewServeMux()
	server.MapHTTP(signalr.WithHTTPServeMux(router), "/chat")
	router.HandleFunc("/", func(w http.ResponseWriter, _ *http.Request) { fmt.Fprintln(w, "signalr-go: hub at /chat") })
	fmt.Println("listening on", addr)
	log.Fatal(http.ListenAndServe(addr, router))
}
