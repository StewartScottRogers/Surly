<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Waiting for the patch releases (factory restarted 2027-01-01)

- **Curl v1.0.3** (tagged 17e3efc8, fixes EXT-345): release run 53166420510 was queued for macOS runners at 11:40 local. When the release and its packages are out: re-pin (`Re-pinning.md`), change or remove the "`curl` v1.0.2 and earlier" warning in the four `mcp+stdio` recipes, and check those recipes.
- **Then, Stewart's order:** stage 1, re-check every open fitness finding on v1.0.3; finish stage 2, which covered only `coap`/`coaps` (report `DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0811.md`, EXT-348 to 351): `signalr`, `socketio`, `webtransport` and the extension options remain; then build a regression script in `DockerServerTests/` that re-runs the findings' acceptance checks. Upstream curl faults are recorded, never copied (`DockerServerTests/CLAUDE.md`).
- **Surl v1.0.1:** Stewart, 2027-01-01, in the Chief of Staff's session: "yes, release Surl v1.0.1". Release run 53177458581 was waiting for macOS runners at 11:40. Tell the Chief of Staff when it is published.
- Both engineers were asked on 2027-01-01 to see their release through.
- From Curl (2027-01-01): on macOS some untrusted chains exit 35 where C curl exits 60 (Curl BL-7694). Check the certificate recipes when a release includes the work.

## After 1.0.0

Since 2026-12-31 the book stands on Surl v1.0.0 and Curl v1.0.2: all 1,264 recipes pass on Linux, Windows and macOS (run 52961194650). The hold on new protocols (ADR-0035) ended with the 1.0.0 release.

1. Fitness review: the latest are `DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0150.md` (broad) and `...T0647.md` (the protocols it barely tested, against real servers): Curl v1.0.2 is public preview, not ready for release, because of EXT-345. Not yet tested: `signalr`, `socketio`, `webtransport`, `coaps`, the extension options.
2. Curl says a patch release follows with the fix for the MASQUE `connect-ip` exit 56 (its BL-7689): re-pin when it is out. The 47 recipes revised on 2026-12-28 and 29 were reviewed on 2027-01-01; all pass on the three platforms (run 53125584453). Open since 2027-01-01: EXT-345 (High), Curl v1.0.2 `mcp+stdio://` runs a program from the current directory (`DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0647.md`). At the next re-pin, check the four `mcp-*-as-a-program` recipes against the fix.
3. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
4. Stewart: the International Standard Book Number and the copyright registration (ADR-0003). The papers are in `Documentation/Planning/Publishing/`; first decide the "Oh Really Media" name (`Trademark-Search.md`).

## Compatibility standard (Stewart, 2027-01-01)

Our one tool that plugs into a host is the session-start hook, `.claude/hooks/pull-at-start.sh` (the `message` skill and the troubleshooter agent are text). To meet `Standards/Compatibility.md` in ohreallymedia it needs: a tiny front door that answers politely when the script cannot run, and says how to turn it off; a switch outside Claude Code that turns it off (the file `%LOCALAPPDATA%\darkfactory\tools-off`, or `~/.local/share/darkfactory/tools-off` without `LOCALAPPDATA`); off after three failures; a time limit on each git call, not only the fetch and the hook's 60 seconds; a record of the Claude Code versions it was tested on; and fault tests (no git, no bash, garbage reply, hang) once AgentJig.Claude's test kit exists. Start scripts are not to be changed yet.

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
