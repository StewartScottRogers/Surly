<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Resumed on 2027-01-02 (Chief of Staff: C: is extended, resume parked work)

The book is published on Surl v1.0.1 and Curl v1.0.5 with the foreword.

Next:

1. Curl v1.0.6: its merge to `master` is approved; Curl tags it under Stewart's standing patch exception once merged and green (Chief of Staff, 2027-01-02); tell the Chief of Staff when it is out. Then re-pin and run `DockerServerTests/regression/` against it.
2. At Surl's next release, re-pin and check the recipes against the 120-second limit on `surl-mcp` tool calls.

Surl's `audit` branch findings stay on that computer only (the `../Surl.audit` worktree): Stewart chose on 2027-01-02 to keep it off GitHub and out of the backup. Never push it. The accepted Critical and High security findings are merged and in Surl v1.0.1 (reported to the Chief of Staff on 2027-01-02). AF-0016 was then reopened at the Chief of Staff's request and the Surl Software Engineer is fixing it: when it is merged, report that and whether it needs a release. Say nothing public about the fault before then.

## After 1.0.0

The hold on new protocols (ADR-0035) ended with the 1.0.0 release.

1. Fitness review: the latest are `DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0150.md` (broad) and `...T0647.md` (the protocols it barely tested, against real servers): Curl v1.0.2 is public preview, not ready for release, because of EXT-345. Not yet tested: `signalr`, `socketio`, `webtransport`, `coaps`, the extension options.
2. EXT-345 (High, `mcp+stdio://` ran a program from the current directory) is fixed in Curl v1.0.3; the re-check confirmed it.
3. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
4. Stewart: the International Standard Book Number and the copyright registration (ADR-0003). The papers are in `Documentation/Planning/Publishing/`; first decide the "Oh Really Media" name (`Trademark-Search.md`).

## Compatibility standard (Stewart, 2027-01-01)

The session-start hook now meets it (`.claude/hooks/README.md`). Still open under rule 4 and 6: it has been tried on Claude Code 2.1.358 on Windows only, not on the two releases before, on macOS or Linux, or daily; AgentJig.Claude's test kit does not exist yet. Start scripts are not to be changed yet.

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
