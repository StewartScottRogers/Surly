<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# webdav-tools facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl 0.4.0-preview.31 (Curl 1aacee858f), 2026-12-24, Windows.

- `surl --webdav` answers `OPTIONS` (`DAV: 1`) and `PROPFIND`. No login is needed to read until `--user` is given. It warns at start unless `--list-directories` is given; a plain `GET` of the folder stays 404.
- `Depth: infinity`, or none: 403 `propfind-finite-depth`. No option changes it.
- Without `--webdav`: `PROPFIND` is 401 to an anonymous client, 501 with `--allow-anonymous`.
- Writes (`MKCOL`, `PUT`, `MOVE`, ...): 401 with no login; 405 with `--allow-anonymous` but no `--allow-uploads`; a `PUT` under a missing folder is 409.
- With `--user` over plain HTTP, `curl -u` alone (Basic) is 403, right password or wrong; add `--digest`. A wrong password with `--digest` is 401. `--allow-plaintext-auth` lets Basic in.
- `curl --webdav-sync` stops at the first failed `GET`, exit 22, and keeps what it had; the next run fetches the rest. `--fault "error;scheme=http;command=GET;path=/b.txt;reply=503;times=1"` shows it.
- `Surl.Api`: `WebDav`; `server.Files.PutAsync` changes the collection while it runs. `surl-mcp`: `--webdav` in `arguments`, then `put_file`.

## Recipes
webdav-tools-serve-a-webdav-collection, webdav-tools-list-and-sync-a-collection, and their `-in-csharp` and `-from-an-agent` twins.
