// Caddy entry point built inside the web-bot-auth plugin's own Go module (see Dockerfile).
package main

import (
	caddycmd "github.com/caddyserver/caddy/v2/cmd"

	_ "github.com/caddyserver/caddy/v2/modules/standard"
	_ "github.com/cloudflareresearch/web-bot-auth/examples/caddy-plugin"
)

func main() { caddycmd.Main() }
