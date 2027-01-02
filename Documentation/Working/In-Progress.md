<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## After the re-pin to Surl v1.0.1 and Curl v1.0.3 (2027-01-01)

- The re-pin is merged and published: 1,263 of 1,264 recipes verified on Linux, Windows and macOS (run 53205611644); the other needed a second try.
- **Stewart's fitness order is done** (2027-01-01): reports `DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T1721.md` and `...T1739.md`, and the regression script `DockerServerTests/regression/` (run it against each new curl release). Upstream curl faults are recorded, never copied (`DockerServerTests/CLAUDE.md`). EXT-352 to 360 are on Curl's board, none in v1.0.4.

- Curl says (2027-01-01) the findings open after stage 1 are fixed: EXT-343, 344, 346, 347 and STD-564, 631, 652, 653 in v1.0.4, EXT-348 to 351 in the release after. Re-pin when v1.0.4 publishes, and re-check them.

## After 1.0.0

The hold on new protocols (ADR-0035) ended with the 1.0.0 release.

1. Fitness review: the latest are `DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0150.md` (broad) and `...T0647.md` (the protocols it barely tested, against real servers): Curl v1.0.2 is public preview, not ready for release, because of EXT-345. Not yet tested: `signalr`, `socketio`, `webtransport`, `coaps`, the extension options.
2. EXT-345 (High, `mcp+stdio://` ran a program from the current directory) is fixed in Curl v1.0.3; the re-check confirmed it.
3. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
4. Stewart: the International Standard Book Number and the copyright registration (ADR-0003). The papers are in `Documentation/Planning/Publishing/`; first decide the "Oh Really Media" name (`Trademark-Search.md`).

## Compatibility standard (Stewart, 2027-01-01)

Our one tool that plugs into a host is the session-start hook, `.claude/hooks/pull-at-start.sh` (the `message` skill and the troubleshooter agent are text). To meet `Standards/Compatibility.md` in ohreallymedia it needs: a tiny front door that answers politely when the script cannot run, and says how to turn it off; a switch outside Claude Code that turns it off (the file `%LOCALAPPDATA%\darkfactory\tools-off`, or `~/.local/share/darkfactory/tools-off` without `LOCALAPPDATA`; no agent creates, moves or deletes it outside a test using its own temporary folder, Chief of Staff 2027-01-01); off after three failures; a time limit on each git call, not only the fetch and the hook's 60 seconds; a record of the Claude Code versions it was tested on; and fault tests (no git, no bash, garbage reply, hang) once AgentJig.Claude's test kit exists. Start scripts are not to be changed yet.

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
