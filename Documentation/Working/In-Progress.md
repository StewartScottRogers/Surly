<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## After the re-pin to Surl v1.0.1 and Curl v1.0.3 (2027-01-01)

- The re-pin is merged and published: 1,263 of 1,264 recipes verified on Linux, Windows and macOS (run 53205611644); the other needed a second try.
- **Stewart's fitness order is done** (2027-01-01): reports `DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T1721.md` and `...T1739.md`, and the regression script `DockerServerTests/regression/` (run it against each new curl release). Upstream curl faults are recorded, never copied (`DockerServerTests/CLAUDE.md`). EXT-352 to 360 are on Curl's board, none in v1.0.4.

- Curl says (2027-01-01) the findings open after stage 1 are fixed: EXT-343, 344, 346, 347 and STD-564, 631, 652, 653 in v1.0.4, EXT-348 to 351 in the release after. Re-pin when v1.0.4 publishes, and re-check them.

- **Re-pinned to Curl v1.0.4** with the Book Quality Editor's findings, published 2027-01-01: 1,264 of 1,264 verified (run 53237976999). The regression script on the v1.0.4 Windows release passes EXT-343 to 346, STD-564 and STD-653; EXT-348 to 360 still fail. **Now re-pinning to v1.0.5:** branch `verify-run/curl-1.0.5` (aafeca0f3), CI run 53264961284; next `Re-pinning.md` steps 7 to 9. The v1.0.5 Windows release passes the regression script through EXT-353; EXT-354 to 360 still fail.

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
