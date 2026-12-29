<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## For the next Curl re-pin

- `masque-serve-a-masque-proxy`: `curl --masque` with a login in the template is refused by surl today, and the recipe says so. Curl has fixed it on its working branch (BL-7562, 2026-12-29); once a release has it, give the login in the template and drop the request written by hand.
- `Curl.Api`: a PUT with a body that is not multipart becomes an upload, as `-T` is, for coap, coaps, memcached, memcacheds, socketio, socketios, syslog, syslogs and webtransport (Curl BL-7583, ADR-2033, on its working branch 2026-12-29). Run the C# recipes of these schemes again, and correct the last line of `Book/editorial/facts/syslog.md`.

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
