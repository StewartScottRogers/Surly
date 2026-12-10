#!/bin/sh
# MODE=everything (default): everything-server on $PORT (default 3001), endpoint /mcp.
# MODE=auth: simple-auth Authorization Server on $AS_PORT and Resource Server on $RS_PORT (streamable HTTP).
#   Advertised URLs are http://localhost:<port>, so publish each port on the same host port number.
set -e
case "${MODE:-everything}" in
  everything) exec mcp-everything-server --port "${PORT:-3001}" ;;
  auth)
    AS_PORT=${AS_PORT:-9000}; RS_PORT=${RS_PORT:-8001}
    mcp-simple-auth-as --port="$AS_PORT" &
    exec mcp-simple-auth-rs --port="$RS_PORT" --auth-server="http://localhost:$AS_PORT" --transport=streamable-http ${OAUTH_STRICT:+--oauth-strict} ;;
  *) echo "unknown MODE $MODE" >&2; exit 2 ;;
esac
