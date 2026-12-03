<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0013: The factory uses at most 64 GB of memory

## Status

Accepted, 2026-12-03, by the author ("yes, add it to the factory policy").

## Context

The factory runs several lanes at once (`lanes` in `factory.yml`), and each lane starts its own builds, test servers, containers and agent runs. Nothing limited the total. One shift's Curl lane alone reached 86 GB, which starves the machine and every other lane.

## Decision

1. **Everything the factory runs at once uses at most 64 GB of memory in total.** That covers the runner, every lane and reviewer run, and everything they start.
2. **Each lane's share is 64 GB divided by `lanes`.** A lane checks free memory before a heavy command and runs it smaller (fewer parallel jobs, one case at a time, a container memory limit) to stay within its share.
3. **A task that cannot fit is parked**, with the measured memory in its Log and a factory task proposing the change. A lane never stops or slows another lane's processes to make room.
4. **The rule lives in `Factory/Policy/Lanes.md`**, which every lane's brief and every reviewer's brief already includes, so no runner change is needed for lanes to see it.

## Alternatives rejected

- **A separate `Policy/Resources.md`.** The runner builds each brief from a fixed list of policy files, and the reviewer's brief includes only `Lanes.md`. A new file would need runner changes before any lane saw it.
- **Only fewer lanes.** One lane alone reached 86 GB, so cutting lanes does not enforce the limit.

## Consequences

- The runner does not yet measure memory itself. Making it refuse to start a lane, or stop one that goes past its share, is a later factory task if the written rule is not enough.
