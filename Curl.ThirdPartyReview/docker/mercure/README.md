# dunglas/mercure:v1.1.6

Mercure hub (Caddy v2.11.7 + Mercure 1.x; AGPL-3.0) as a second SSE server for `--sse` (Part B), with stored
history and **`Last-Event-ID` replay**, `retry:` and `event:` fields. Digest `sha256:27845c71dd26…`, 210 MB.

Run (key generated at start; `anonymous` lets subscribers in without a token; the bolt transport keeps history —
the default transport keeps none):

    KEY=$(openssl rand -hex 32)
    docker run -d --name <id>-mercure -p 127.0.0.1:<P>:80 -e SERVER_NAME=:80 \
      -e MERCURE_PUBLISHER_JWT_KEY=$KEY -e MERCURE_SUBSCRIBER_JWT_KEY=$KEY \
      -e "MERCURE_EXTRA_DIRECTIVES=anonymous
    transport bolt {
      path /data/mercure.db
    }" dunglas/mercure:v1.1.6
    H=http://127.0.0.1:<P>/.well-known/mercure
    PUB=$(MSYS_NO_PATHCONV=1 docker exec <id>-mercure caddy mercure-token --dev --aud $H | tail -1)

Smoke (2026-12-02, Git for Windows curl 8.22):

    curl -H "Authorization: Bearer $PUB" -d topic=https://example.com/t -d data=msg1 $H   -> 200 urn:uuid:… (x3)
    curl -d topic=… -d data=x $H (no token)                                                -> 401 + WWW-Authenticate resource_metadata
    curl -N -m 2 -H "Last-Event-ID: earliest" "$H?match=https://example.com/t"             -> id:/data: msg1, msg2, msg3
    curl -N -m 2 -H "Last-Event-ID: <id of msg1>" "$H?match=https://example.com/t"         -> msg2, msg3 only;
                                                                    response header Mercure-Last-Event-Id echoes it
    live: publish with -d retry=1500 -d type=greeting           -> "event: greeting", "retry: 1500", "id:", "data:"
    private=on update, anonymous subscriber                      -> not delivered

Gotchas (Mercure 1.x changed the protocol):
- Subscribe with `match=` (or `match_urlpattern=`); `topic=` → 400 "unknown topic matcher query parameter".
- Replay works with the `Last-Event-ID` **header**; the `lastEventID=` query parameter replayed nothing.
- Tokens must be RFC 9068 (`typ: at+jwt`, `iss` https://localhost, `aud` = hub URL, `client_id`, `jti`) with an
  RFC 9396 `authorization_details` claim. Mint them with `caddy mercure-token`; the old `{"mercure":{"publish":["*"]}}`
  claim gets 403.
- The stream never ends on its own: use `-m`. A subscriber first gets a `:` comment line.
