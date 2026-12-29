<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# memcached facts
Checked against: Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33, 2026-12-28, Windows. The whole agreement: Documentation/Planning/Protocols-In-Work/Memcached.md.

- The URL path is the command and its key; the value is `-d`. A value is written with nothing added, any other answer as a line.
- Exits: no such key 78, `NOT_STORED` 25, login 67, server error 8, bad path 3, data missing or not wanted 2.
- `touch/<key>?exptime=-1` expires a key at once: no waiting in a test.
- With no login, a `get` is `CLIENT_ERROR unauthenticated`, 67, but a `set` is read as a login: `CLIENT_ERROR bad authentication token format`, 8.
- In process: `server.MemcachedItems` (`SetAsync`, `GetAsync`, `ListAsync`). Agent: `run_store_operation`, store `memcached`, `set_item`, `read_item`, `list_items`; `key` and `value` are base64, and a plain word that is valid base64 (`greeting`) is taken as other bytes.
