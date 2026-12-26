<!-- Copyright (c) 2026 Stewart Rogers. -->
# Syslog: what Surl and Curl both build

- **Status:** Version 2, approved by Stewart on 2026-12-26. Version 1 was approved on 2026-12-25; "What changed" at the end lists the difference.
- **Surl builds** a collector that receives syslog messages. **Curl builds** a client that sends them.
- **Standards:** RFC 5424 (the message), RFC 5426 (UDP), RFC 6587 (TCP), RFC 5425 (TLS). The two schemes are ours; none is registered.

This file says only what the two programs must agree on. How each one builds its half is its own decision. The standards win over this file: a conflict is a fault here, to be reported.

## The two schemes

| Scheme | Carried by | Default port |
|---|---|---|
| `syslog://host[:port]/` | UDP, or TCP when asked for | 514 |
| `syslogs://host[:port]/` | TLS over TCP | 6514 |

`--syslog-transport` chooses the carrier for `syslog://`, as `--dns-transport` does for `dns://`.

| Program | Values | Default |
|---|---|---|
| Curl | `udp` or `tcp` | `udp` |
| Surl | a list of `udp`, `tcp` | `udp,tcp`, both on the same port |

`syslogs://` is always TLS, and the option does not change it.

## Curl: sending

- `-d <text>` sends one message with that text. `-d ""` sends a message with no text.
- `-T <file>` sends one message for each line, in order, over one connection. A line's ending is not sent, and empty lines are skipped.
- With neither, there is nothing to send: exit 2.

The rest of the message comes from the URL's query. Values are percent-decoded.

| Key | Sets | When not given |
|---|---|---|
| `facility` | `kern`, `user`, `mail`, `daemon`, `auth`, `syslog`, `lpr`, `news`, `uucp`, `cron`, `authpriv`, `ftp`, `local0` to `local7`, or 0 to 23 | `user` |
| `severity` | `emerg`, `alert`, `crit`, `error`, `warning`, `notice`, `info`, `debug`, or 0 to 7 | `notice` |
| `host` | HOSTNAME | this computer's host name |
| `app` | APP-NAME | `curl` |
| `procid` | PROCID | `-` |
| `msgid` | MSGID | `-` |
| `time` | TIMESTAMP, in RFC 5424's form | now, in UTC |
| `sd` | STRUCTURED-DATA, as written in the message | `-` |

- An unknown key, a key given twice, a value RFC 5424 does not allow, or a path other than `/` is a malformed URL: exit 3, and nothing is sent.
- Every message is RFC 5424, version 1. The text is sent as given, with no byte order mark.
- Over TCP and TLS every message is framed by its length (octet counting). When the last is sent, Curl closes its side; over TLS it sends `close_notify` first.
- Syslog has no reply. Nothing is written to stdout, and exit 0 means **sent**, not received. Over UDP a message can be lost with nobody told. The help must say so.
- Syslog has no login, so `-u` is refused with exit 4 rather than ignored.

| What went wrong | Exit |
|---|---|
| Host not found | 6 |
| TCP or TLS connection refused | 7 |
| Message too large for one UDP datagram, or a send that fails | 55 |
| Certificate not trusted | 60 |
| `--ssl-reqd` with `syslog://` | 64 |

## Surl: receiving

- **Both formats.** A message that starts `<number>1 ` is read as RFC 5424. Any other that starts `<number>` is read as the older BSD format (RFC 3164), which many devices still send.
- **Both framings.** Over TCP and TLS, a frame that starts with a digit is counted by length. One that starts with `<` ends at a line feed.
- **Anything else** is kept too, marked malformed with the reason. A test needs to see what its program really sent. The reason travels beside the message as the bus header `syslog-malformed`, which an MQTT 5 subscriber sees as a user property.
- **A frame with no readable length**, over TCP and TLS, is malformed. That is one that starts with neither a digit nor `<`, one whose count starts with `0`, or one whose digits are followed by anything but a space. It ends at the next line feed or at the end of the connection, and the connection stays open.
- **A frame the sender cuts off**, by closing before the line feed or before all the counted bytes have come, is malformed too, and is kept with the bytes received.
- **Nothing is answered**, on any carrier.

### Where a message goes

Each message is published to the message bus Surl's brokers already share, on the topic `syslog/<facility>/<severity>`, such as `syslog/local0/error`. Facilities 12 to 15 have no name here, so the topic has their number, such as `syslog/12/error`. A malformed one goes to `syslog/malformed`. The payload is the message exactly as received, without its framing.

So a test reads messages with what exists today: the control endpoint's topic log, or a subscriber on another protocol, such as `mqtt5://`. With `-v`, Surl also logs one line for each message with its fields.

### Who may send

- Nobody can log in over `syslog://`, so a `syslog` listen URL needs `--allow-anonymous`. Without it Surl refuses to start, with exit 2 and a message that names the option. Dropping every message in silence would look like a network fault.
- `syslogs://` needs `--cert` or `--self-signed`, else exit 58. A client certificate that `--cacert` verifies identifies the sender. Without one, `--allow-anonymous` is needed here too.
- `--max-message` limits a framed message, a malformed one included. A longer one closes the connection and is logged. `--idle-timeout` closes a silent connection.
- `--fault` works as for the other protocols: `delay` and `drop`, and `out-of-space`, which the message bus applies to every publish. `error` is refused, because syslog has no reply to put one in, and `refuse-login`, because it has no login.

## Test cases both must pass

Every case uses `host=web1&time=2026-12-25T10:00:00Z`, so the bytes never change. **Curl must send exactly these bytes. Surl must accept them and publish them to the topic shown.** Lengths are in bytes.

| Case | Sent with | Message | Length | Topic |
|---|---|---|---|---|
| S1 | `-d hello` | `<13>1 2026-12-25T10:00:00Z web1 curl - - - hello` | 48 | `syslog/user/notice` |
| S2 | `-d "disk full"`, `facility=local0&severity=error&app=backup&procid=42&msgid=DISK` | `<131>1 2026-12-25T10:00:00Z web1 backup 42 DISK - disk full` | 59 | `syslog/local0/error` |
| S3 | `-d shipped`, `sd=%5Border%4032473%20id%3D%227%22%20note%3D%22a%5C%5Db%22%5D` | `<13>1 2026-12-25T10:00:00Z web1 curl - - [order@32473 id="7" note="a\]b"] shipped` | 81 | `syslog/user/notice` |
| S4 | `-d café` in UTF-8 | `<13>1 2026-12-25T10:00:00Z web1 curl - - - café` | 48 | `syslog/user/notice` |
| S5 | `-T` with the lines `one`, empty, `two` | two messages like S1, ending `one` and `two`, in that order | 46 each | `syslog/user/notice` |
| S6 | `-d ""` | `<13>1 2026-12-25T10:00:00Z web1 curl - - -` | 42 | `syslog/user/notice` |

Over TCP and TLS, S1 is `48 ` followed by the message, and S5 is `46 ` and the first message, then `46 ` and the second, with nothing between them.

Cases for one program alone:

| Case | Program | Given | Expected |
|---|---|---|---|
| R1 | Surl | `<34>Oct 11 22:14:15 mymachine su: 'su root' failed for lonvick on /dev/pts/8` | BSD format, `syslog/auth/crit` |
| R2 | Surl | S1 over TCP, ended by a line feed, with no length | the same as S1 |
| R3 | Surl | the UDP datagram `hello` | `syslog/malformed`, and Surl keeps serving |
| R4 | Surl | `<192>1 - - - - - -` | `syslog/malformed`: 191 is the highest priority |
| R5 | Surl | S1 over TCP, arriving one byte at a time | the same as S1 |
| R6 | Surl | over one TCP connection: `hello` and a line feed, then S1 with its length | `hello` to `syslog/malformed`, then the same as S1 |
| R7 | Surl | as R6, with `048 hello` in place of `hello`, and again with `12x` | `048 hello`, and `12x`, to `syslog/malformed`, then the same as S1 |
| R8 | Surl | `48 <13>1` over TCP, then the sender closes | `<13>1` to `syslog/malformed` |
| R9 | Surl | `<99>1 - - - - - -` | `syslog/12/error` |
| C1 | Curl | `severity=loud` | exit 3, nothing sent |
| C2 | Curl | `colour=red` | exit 3, nothing sent |
| C3 | Curl | `--syslog-transport tcp` to a closed port | exit 7 |
| C4 | Curl | `syslogs://` to a self-signed certificate, without `-k` or `--cacert` | exit 60 |

## Working at the same time

Neither program waits for the other. Until both have a release, each tests against programs that are not ours:

- **Surl** receives from `logger`, from util-linux, over UDP and TCP, and from rsyslog over TLS.
- **Curl** sends to rsyslog and to syslog-ng, over all three carriers.

Expected bytes come from the standards and the tables above, never from the other program.

## Not in the first version

Each can be added later without changing anything above.

- Syslog over DTLS (RFC 6012).
- Curl sending the BSD format, or ending messages with a line feed.
- Curl receiving messages.
- Surl forwarding messages to another collector.
- Signed messages (RFC 5848).

## Done when

1. Surl and Curl have each released it, with their own tests, help and AI help.
2. Cases S1 to S6 pass with a released Curl sending to a released Surl, on Windows, Linux and macOS, over UDP, TCP and TLS.
3. The book has at least one set of recipes for `syslog` and one for `syslogs`: console, C# and agent (ADR-0023).
4. Syslog moves from `candidate-protocols.yml` to `protocols.yml`.

## What changed

- **Version 2**, 2026-12-26, from Surl's questions (Surl ADR-0232). Only Surl's half changes: where a frame with no readable length ends, frames that are cut off, the `syslog-malformed` header, the topic for facilities 12 to 15, the `out-of-space` and `refuse-login` faults, and cases R6 to R9. What Curl sends is the same as in version 1.
