<!-- Copyright (c) 2026 Stewart Rogers. -->
# Memcached: what Surl and Curl both build

- **Status:** Draft 1, 2026-12-26. **Not approved: build nothing from it yet.**
- **Surl builds** a stand-in cache. **Curl builds** a client that sends one command for each URL.
- **Standard:** memcached's own [protocol.txt](https://github.com/memcached/memcached/blob/1.6.39/doc/protocol.txt), the text protocol. The replies below were read from the source of memcached 1.6.39. The two schemes are ours; none is registered.

This file says only what the two programs must agree on. How each one builds its half is its own decision. The standard wins over this file: a conflict is a fault here, to be reported.

## The two schemes

| Scheme | Carried by | Default port |
|---|---|---|
| `memcached://host[:port]/` | TCP | 11211 |
| `memcacheds://host[:port]/` | TLS over TCP | 11211 |

Memcached has no port of its own for TLS, so both use the same one, as `redis` and `rediss` do.

## Curl: one command for each URL

The path is the command and its arguments, as in `redis://`. Each part is percent-decoded. Several URLs in one run go over one connection, in order.

| URL path | Data | Prints when it works |
|---|---|---|
| `/get/<key>` | none | the value |
| `/gat/<key>?exptime=60` | none | the value, and sets when it expires |
| `/set/<key>`, `/add/<key>`, `/replace/<key>` | `-d` or `-T` | `STORED` |
| `/append/<key>`, `/prepend/<key>` | `-d` or `-T` | `STORED` |
| `/delete/<key>` | none | `DELETED` |
| `/incr/<key>/<number>`, `/decr/<key>/<number>` | none | the new number |
| `/touch/<key>?exptime=60` | none | `TOUCHED` |
| `/flush_all` | none | `OK` |
| `/version` | none | `VERSION` and the server's version |
| `/stats` | none | one `STAT` line for each |

- **A value is written exactly as stored**, with nothing added, so `-o` saves the same bytes that went in. Every other reply is written as a line that ends with a line feed.
- `-d ""` stores an empty value. A storage command with neither `-d` nor `-T` ends with exit 2.
- `exptime` and `flags` go in the query. `exptime` means what memcached means by it: 0 is never, up to 2592000 is seconds from now, more is a Unix time, and below 0 is expired already. `flags` is 0 to 4294967295. Both are 0 when not given, except that `gat` and `touch` need an `exptime`. Only `set`, `add` and `replace` take `flags`; they, `gat` and `touch` take `exptime`.
- A malformed URL ends with exit 3, and nothing is sent. That is an unknown command or query key, a key given twice, a missing or extra part, a value out of range, or a cache key that is empty, longer than 250 bytes, or holds a space or a control character.

### Logging in

`-u user:password`, or the same in the URL, sends memcached's text login once for each connection, before the first command: `set auth 0 0 <length>`, then the user name, a space and the password. A name or password that is empty or holds a space or a control character cannot be sent this way: exit 67, and nothing is sent.

### When it does not work

Nothing is written to stdout.

| What went wrong | Exit |
|---|---|
| No such key: a `get` or `gat` that finds nothing, or `NOT_FOUND` | 78 |
| `NOT_STORED`: `add` when the key is there; `replace`, `append` or `prepend` when it is not | 25 |
| Login refused, or `CLIENT_ERROR unauthenticated` | 67 |
| Any other `ERROR`, `CLIENT_ERROR` or `SERVER_ERROR`, or a reply that cannot be read | 8, with the server's text |
| Host not found | 6 |
| Connection refused | 7 |
| Connection ends before the whole reply | 56 |
| Certificate not trusted | 60 |

A missing key is an error so that a script can tell it from an empty value.

## Surl: the stand-in cache

- **Commands:** `get`, `gets`, `gat`, `gats`, `set`, `add`, `replace`, `append`, `prepend`, `cas`, `delete`, `incr`, `decr`, `touch`, `flush_all` (with its delay), `version`, `verbosity`, `stats` and `quit`. `noreply`, several keys in one `get`, and commands sent without waiting for replies all work, because client libraries use them.
- **Any other command** gets `ERROR`, and the connection stays open.
- **Items** live in memory and go when the server stops. Nothing is removed to make room. They are apart from the Redis keys.
- **A value over 1 MiB** (1048576 bytes) gets `SERVER_ERROR object too large for cache`, as memcached's own default does. Its bytes are read and dropped, and an older value under that key goes too.
- **A test can** seed, read, list and reset the items from outside the protocol, as it can for Redis keys. How is Surl's decision.

### Who may use it

- As with `redis://`, a client must log in unless `--allow-anonymous` is given. Before that, every command gets `CLIENT_ERROR unauthenticated`.
- The login is the text one above. A right one gets `STORED`; a wrong one gets `CLIENT_ERROR authentication failure`.
- Over `memcached://` the password crosses in clear text, so even a right one is refused unless `--allow-plaintext-auth` is given.
- `memcacheds://` needs `--cert` or `--self-signed`, else exit 58.

### Faults

`--fault` works as for the other protocols. `error` answers with a `SERVER_ERROR` line, `out-of-space` with `SERVER_ERROR out of memory storing object`, and `refuse-login` with `CLIENT_ERROR authentication failure`.

## Test cases both must pass

They run in this order on one empty cache. **Curl must send exactly these bytes, and Surl must answer with exactly these.** `\r\n` is a carriage return and a line feed.

| Case | Sent with | Request | Reply | Curl prints | Exit |
|---|---|---|---|---|---|
| M1 | `/set/greeting`, `-d hello` | `set greeting 0 0 5\r\nhello\r\n` | `STORED\r\n` | `STORED` | 0 |
| M2 | `/get/greeting` | `get greeting\r\n` | `VALUE greeting 0 5\r\nhello\r\nEND\r\n` | `hello`, with no line feed | 0 |
| M3 | `/get/missing` | `get missing\r\n` | `END\r\n` | nothing | 78 |
| M4 | `/add/greeting`, `-d again` | `add greeting 0 0 5\r\nagain\r\n` | `NOT_STORED\r\n` | nothing | 25 |
| M5 | `/set/caf%C3%A9?flags=7&exptime=60`, `-d ""` | `set café 7 60 0\r\n\r\n` | `STORED\r\n` | `STORED` | 0 |
| M6 | `/get/caf%C3%A9` | `get café\r\n` | `VALUE café 7 0\r\n\r\nEND\r\n` | nothing | 0 |
| M7 | `/append/greeting`, `-d` with a line feed and `END` | `append greeting 0 0 4\r\n\nEND\r\n` | `STORED\r\n` | `STORED` | 0 |
| M8 | `/get/greeting` | `get greeting\r\n` | `VALUE greeting 0 9\r\nhello\nEND\r\nEND\r\n` | `hello`, a line feed, `END` | 0 |
| M9 | `/set/visits`, `-d 9` | `set visits 0 0 1\r\n9\r\n` | `STORED\r\n` | `STORED` | 0 |
| M10 | `/incr/visits/1` | `incr visits 1\r\n` | `10\r\n` | `10` | 0 |
| M11 | `/decr/visits/50` | `decr visits 50\r\n` | `0\r\n` | `0` | 0 |
| M12 | `/incr/greeting/1` | `incr greeting 1\r\n` | `CLIENT_ERROR cannot increment or decrement non-numeric value\r\n` | nothing | 8 |
| M13 | `/touch/greeting?exptime=-1` | `touch greeting -1\r\n` | `TOUCHED\r\n` | `TOUCHED` | 0 |
| M14 | `/get/greeting` | `get greeting\r\n` | `END\r\n` | nothing | 78 |
| M15 | `/delete/visits` | `delete visits\r\n` | `DELETED\r\n` | `DELETED` | 0 |
| M16 | `/delete/visits` | `delete visits\r\n` | `NOT_FOUND\r\n` | nothing | 78 |
| M17 | `/flush_all` | `flush_all\r\n` | `OK\r\n` | `OK` | 0 |

With an account `alice:s3cret`, and `--allow-plaintext-auth` when there is no TLS:

| Case | Sent with | Login sent first | Reply | Exit |
|---|---|---|---|---|
| L1 | `-u alice:s3cret` | `set auth 0 0 12\r\nalice s3cret\r\n` | `STORED\r\n`, then the command runs | that of the command |
| L2 | `-u alice:wrong` | `set auth 0 0 11\r\nalice wrong\r\n` | `CLIENT_ERROR authentication failure\r\n` | 67 |
| L3 | no `-u`, `/get/greeting` | nothing; `get greeting\r\n` is sent | `CLIENT_ERROR unauthenticated\r\n` | 67 |

Cases for one program alone:

| Case | Program | Given | Expected |
|---|---|---|---|
| R1 | Surl | `get a b c\r\n` when `a` and `c` are stored | their two `VALUE` blocks, then `END\r\n` |
| R2 | Surl | M1 with `noreply`, and M2, sent together | only the reply to M2 |
| R3 | Surl | `gets`, then two `cas` with the number it gave | `STORED\r\n`, then `EXISTS\r\n` |
| R4 | Surl | `cas` for a key that is not there | `NOT_FOUND\r\n` |
| R5 | Surl | `get` with a key of 251 bytes | `CLIENT_ERROR bad command line format\r\n` |
| R6 | Surl | `set greeting 0 0 5\r\nhelloXX` | `CLIENT_ERROR bad data chunk\r\n` |
| R7 | Surl | `GET greeting\r\n`, then M2 | `ERROR\r\n`, then the reply to M2: names are lower case |
| R8 | Surl | M1, arriving one byte at a time | the same as M1 |
| C1 | Curl | `/get/two%20words`, and a key of 251 bytes | exit 3, nothing sent |
| C2 | Curl | `/fetch/greeting`, and `/get/greeting?colour=red` | exit 3, nothing sent |
| C3 | Curl | `/set/greeting` with neither `-d` nor `-T` | exit 2, nothing sent |
| C4 | Curl | `memcacheds://` to a self-signed certificate, without `-k` or `--cacert` | exit 60 |

## Working at the same time

Neither program waits for the other. Until both have a release, each tests against programs that are not ours:

- **Surl** answers at least two client libraries, such as pymemcache and libmemcached.
- **Curl** talks to memcached itself, with and without its login (`-Y`) and its TLS (`-Z`).

Expected bytes come from the standard and the tables above, never from the other program.

## Not in the first version

Each can be added later without changing anything above.

- **The meta commands** (`mg`, `ms`, `md`, `ma`, `mn`). Surl answers `ERROR`, as memcached did before it had them. A client library that speaks only these cannot use the first version.
- The binary protocol, which memcached has deprecated, and SASL, which needs it.
- UDP, which memcached itself turns off by default because it was used to flood others.
- Curl sending `gets`, `gats` and `cas`, or asking for several keys in one URL.
- Removing old items to make room, and memcached's own management commands.

## Done when

1. Surl and Curl have each released it, with their own tests, help and AI help.
2. Cases M1 to M17 and L1 to L3 pass with a released Curl and a released Surl, on Windows, Linux and macOS, over TCP and TLS.
3. The book has at least one set of recipes for `memcached` and one for `memcacheds`: console, C# and agent (ADR-0023).
4. Memcached moves from `candidate-protocols.yml` to `protocols.yml`.
