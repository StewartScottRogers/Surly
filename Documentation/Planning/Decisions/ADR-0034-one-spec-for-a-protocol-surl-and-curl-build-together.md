<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0034: One spec for a protocol Surl and Curl build together

## Status

Accepted, 2026-12-25, amended 2026-12-27 (decision 5), by the author ("approve Syslog", to the way of working described here). Extends ADR-0024.

## Context

The ranked list of protocols to come (ADR-0024) says what could be added. Nothing said which one is being built, and nothing kept a server in Surl and a client in Curl to the same URLs, ports and defaults while both are being written. Each program has its own repository, its own rules and its own sessions.

## Decision

1. **A third status.** An entry in `Book/references/candidate-protocols.yml` may be `in work`. The appendix and the website list it first, apart from the ranked candidates.
2. **One page tracks them all**: `Documentation/Planning/Protocols-In-Work/README.md`.
3. **One spec for each protocol**, in the same folder. It holds only what both programs must agree on, with test cases in exact bytes. The author approves it before it is sent.
4. **The programs build at the same time.** Each tests against software that is not ours until the other has a release. Neither takes its expected bytes from the other.
5. **This repository coordinates by message.** It asks; the programs' own sessions write the code under their own rules. A change to an approved spec is decided here when the answer is known, and goes to both; the author is told, and is asked only what he alone can decide ("Do not ask dumb questions you already know the answer to", 2026-12-27).

## Consequences

- Work moves only while a session is running in the program's repository.
- The first protocol is Syslog.
