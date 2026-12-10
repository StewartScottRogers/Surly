# ghcr.io/jelmer/xandikos:v0.4.11

Xandikos 0.4.11 (Python CalDAV/CardDAV server, GPL-3.0) as a WebDAV server for the port's `--webdav-*` options
(Part B): PROPPATCH of known properties, RFC 6578 `sync-collection` REPORT with sync tokens, ETags, MKCOL, DELETE.
Digest `ghcr.io/jelmer/xandikos@sha256:8a5f350efb87e48079e24ed9256e3029f89cddc6af8ababa2c428fb8f1302b90`, 342 MB.

Run (no auth: see limits). `AUTOCREATE=1 DEFAULTS=1` creates `/user/calendars/calendar/` and
`/user/contacts/addressbook/`:

    docker run -d --name <id>-xand -p 127.0.0.1:<P>:8000 -e AUTOCREATE=1 -e DEFAULTS=1 ghcr.io/jelmer/xandikos:v0.4.11

Clean up: `docker rm -fv <id>-xand` (the image declares a `/data` volume; `-v` removes it).

## Smoke results (2026-12-04, Git for Windows curl 8.22, P=39850, `B=http://127.0.0.1:39850/user/calendars/calendar`)

| Request | Result |
|---|---|
| `-X PROPFIND -H "Depth: 1" http://127.0.0.1:39850/user/calendars/` | 207 |
| `-T ev1.ics -H "Content-Type: text/calendar" $B/ev1.ics` | 201, `ETag` |
| `-X PROPPATCH -H "Content-Type: application/xml"` set `D:displayname` + Apple `calendar-color` on `$B/` | 207, propstat 200; PROPFIND reads both back |
| PROPPATCH `D:remove` of `D:displayname` | 207, propstat 200 |
| PROPPATCH set an arbitrary dead property `{urn:x-test:}color` (on the calendar, on a plain MKCOL collection, on a resource) | 207 with propstat **403 Forbidden** |
| `-X REPORT` `sync-collection` with empty `D:sync-token`, `sync-level 1` | 207: every member with `getetag`, plus `D:sync-token` |
| PUT `ev2.ics`, DELETE `ev1.ics`, REPORT with the first token | 207: `ev2.ics` 200 with ETag, `ev1.ics` `HTTP/1.1 404 Not Found`, new token |
| REPORT with `D:sync-token` `bogus-token` | **412** `<D:error><D:valid-sync-token/>` |
| PROPFIND without a `Content-Type` on the body | 415 `Unsupported media type 'application/x-www-form-urlencoded'` (curl `--data-binary` default) |

Limits:
- **No arbitrary dead properties**: only properties Xandikos knows (displayname, calendar-color, calendar-description,
  …) can be set; any other name gets a 403 propstat. The 403 is a clean refusal; rclone serve webdav
  instead answers 200 and drops the property (see `docker/rclone`). True dead properties still need another server.
- No authentication on plain HTTP: `HTPASSWD` is refused unless `AUTOCERT` (TLS) is on ("Basic authentication sends
  credentials in cleartext"); this run did not set up TLS.
- Request bodies must carry `Content-Type: application/xml` (or `text/xml`).
