<!-- Copyright (c) 2026 Stewart Rogers. -->
# Protocols in work

New protocols that Surl and Curl are building now, and how far each one is (ADR-0034). The ranked list they are picked from is `Book/references/candidate-protocols.yml`.

| Protocol | Spec | Surl (server) | Curl (client) | Recipes | Next step |
|---|---|---|---|---|---|
| None: on hold until the book is released (ADR-0035) | | | | | |

## How one protocol goes through

1. Stewart picks it. Its entry in `candidate-protocols.yml` gets the status `in work`, and a row here.
2. A session here writes its spec: the URLs, ports, options, security defaults, what is left out, and test cases with exact bytes. Stewart approves it.
3. The spec goes to Surl and to Curl as a `request` message each, with a link to the commit that holds it. Each decides how to build its half, and tests against programs that are not ours until the other has a release.
4. A question or a change comes back as a message. It is settled here, without asking Stewart, when the standard, the real program, an earlier decision or a clear recommendation gives the answer (Stewart, 2026-12-27). A changed spec goes to both programs at once, as a new version number, and Stewart is told what was decided. Ask him only what he alone can decide.
5. When both have released it, the book moves to those releases (`Documentation/Working/Re-pinning.md`), the shared cases are run between the two (`shared_cases.py`, which the verify workflow runs on each platform), and the recipes are written.
6. The entry moves to `protocols.yml`, and its row moves to the list below.

Update the row whenever a message or a release changes it, and add a line to the log.

## Log

- 2026-12-25: Stewart approved starting Syslog. Draft 1 of its spec written.
- 2026-12-25: Stewart approved the spec as version 1. It was sent to Surl and to Curl as a request each.
- 2026-12-26: Curl accepted. It worked out the lengths of S1 to S6 again and found nothing in the spec to change.
- 2026-12-26: Surl accepted, and asked for one change to the spec: where a TCP or TLS frame ends that starts with neither a digit nor `<`. It proposes the next line feed or the end of the connection, publishing the bytes to `syslog/malformed`, keeping the connection open, with `--max-message` still applying. Only that case waits for the answer. Not decided yet.
- 2026-12-26: Surl wrote its decision record (Surl ADR-0232) and sent five points, message `20261226T203019Z-Surl-to-Surly-Syslog-spec-questions-from-Surl-s-decision-record-2e3ef976-26806`. Surl builds its proposals until there is an answer.
  - For Stewart, 1: the rule above also for a count that starts with `0`, and for digits followed by anything but a space.
  - For Stewart, 2: facilities 12 to 15 have no names in the spec. Surl uses the number in the topic, such as `syslog/12/error`.
  - To confirm, 3: a frame that the sender cuts off goes to `syslog/malformed` with the bytes received.
  - To confirm, 4: the reason a message is malformed travels as the bus header `syslog-malformed`.
  - To confirm, 5: the `out-of-space` fault works too, and `refuse-login` is refused like `error`.
- 2026-12-26: Stewart approved all five as version 2 of the spec. Surl and Curl were told.
- 2026-12-26: Curl settled three cases that the spec leaves open and that concern only Curl, so the spec stays as it is. For the recipes: a `-T` line over 1 MiB is refused with exit 55; a user name or password in the URL is refused with exit 4, as `-u` is; a `-T` file with no text in it sends nothing and gives exit 0.
- 2026-12-26: Surl's board has its half done, version 2 and its cases R6 to R9 included. Its next release is being prepared.
- 2026-12-26: Curl's client is written, on its working branch. Its Windows build sent S1 to S6 to rsyslog 8.2504.0 and syslog-ng 4.13.1 over UDP, TCP and TLS, and every field they read matches the spec.
  - For the shared TLS runs and the `syslogs` recipes: on Windows, `--cacert` with a private CA whose certificates say nothing about revocation ends with exit 60. This is the known Windows behaviour in `Book/editorial/facts/tls.md`, where the book uses `--ssl-no-revoke`. Curl suggests the narrower `--ssl-revoke-best-effort`: try it first. A single self-signed certificate usually needs neither. Not measured by Curl on Linux or macOS.
- 2026-12-26: Memcached. ohreallymedia passed on that Stewart picked it as the next protocol, in its session that day. Draft 1 of its spec written; its replies were read from memcached 1.6.39's source and not yet tried against a running one. Its entry in `candidate-protocols.yml` stays `candidate` until Stewart approves the spec, because `in work` tells readers that it is being built.
- 2026-12-26: Surl and Curl each sent remarks on Memcached draft 1, and draft 2 takes them all in. The largest: a login sent to a server that needs none is stored as an item, password and all, so Curl asks with `version` first. For the `memcacheds` recipes on Windows, the note on private CAs above holds too.
- 2026-12-27: Surl released its half of Syslog in v0.4.0-preview.36. Cases S1 to S6 and R1 to R9 pass against it from outside, over UDP and TCP on Windows.
- 2026-12-26: Stewart approved Memcached draft 2 as version 1 of the spec. It was sent to Surl and to Curl as a request each, and its entry in `candidate-protocols.yml` is now `in work`.
- 2026-12-27: Surl accepted Memcached and has started, with a decision record first.
- 2026-12-27: Curl accepted Memcached and has started. It will also run its client against memcached 1.6.39 itself, and report any case where the real server differs from the spec. A Curl release needs Stewart's own yes, given in Curl's session.
- 2026-12-27: Surl decided how it builds Memcached (Surl ADR-0234) and sent seven questions on version 1, message `20261227T130744Z-Surl-to-Surly-Seven-questions-about-version-1-of-the-memcached-spec-2e3ef976-352167`. None changes Curl's half:
  1. A value of exactly 1048576 bytes: store it, as the spec says, or refuse it, as memcached does, because it counts the key and a header too?
  2. `append` or `prepend` that would pass 1 MiB: `NOT_STORED` and the old value kept, as memcached does?
  3. A login of more than two words: refuse it, as the spec says, or use the first two, as memcached does?
  4. Add `CLIENT_ERROR bad command line termination` for a login whose data does not end with `\r\n`?
  5. A right login over `memcached://` without `--allow-plaintext-auth`: refused under `--allow-anonymous` too?
  6. Accept control characters in a key, as memcached does?
  7. Close the connection without a reply on an unknown command whose line ends in `HTTP/x`, as memcached does?
- 2026-12-27: Version 2 of the Memcached spec answers all seven: memcached is followed in 2, 3, 4, 6 and 7, version 1 stands in 1, and 5 is yes. Stewart had been asked, and answered that a session does not ask what it already knows. Surl and Curl were told.
- 2026-12-27: Version 3 of the Memcached spec gives `exptime` a range, after Curl measured a running memcached 1.6.39. Curl refuses what is outside it; Surl does what memcached does. Decided here. Curl also measured that `decr` pads the stored value, as the spec says.
- 2026-12-27: Curl ran M1 to M17 and L1 to L4 against memcached 1.6.39, without TLS: every reply matches the spec. R11 differs when lines arrive together, because memcached then sends only the last reply. Decided here, in version 4: Surl keeps one reply for each line, so that it always answers the same way.
- 2026-12-27: Surl released its half of Memcached in v0.4.0-preview.37, built to version 4. Every shared case and every case for Surl (M1 to M17, L1 to L4, R1 to R22) passes against it from outside, over TCP and TLS on Windows. Surl also ran it with client libraries that are not ours, on Linux. Surl refuses most negative `flags`, as memcached's `safe_strtoul` does; the spec does not mention it, and Curl never sends one.
- 2026-12-28: Curl released both clients, Syslog and Memcached, in v0.4.0-preview.33, with macOS packages.

- 2026-12-28: The book moved to Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33. The shared cases between the two releases: 142 checks, none wrong, on Windows. Twelve recipes written, a set each for `syslog`, `syslogs`, `memcached` and `memcacheds`. A thing the recipes found: over Memcached with no login, a client's first `set` is read as a login, so Curl exits 8 with `bad authentication token format`, not 67. memcached does the same (case R12), so the spec stays.

## Finished

| Protocol | Spec | Surl | Curl | Recipes |
|---|---|---|---|---|
| Syslog | [Version 2](Syslog.md) | v0.4.0-preview.36 | v0.4.0-preview.33 | `syslog-check-what-a-program-logs`, `syslogs-collect-messages-over-tls` |
| Memcached | [Version 4](Memcached.md) | v0.4.0-preview.37 | v0.4.0-preview.33 | `memcached-store-and-read-a-value`, `memcacheds-log-in-over-tls` |
