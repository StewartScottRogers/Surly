<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-03-seeding-and-resetting-between-tests

Verdict: accept with fixes

Scope: the 15 rewritten programs, read diff by diff against the human-readable-csharp skill and against every case's `stdout` and `exit` in recipe.yml. Every recipe has a fresh verified.yml (2026-12-07, 09:49 to 09:50, after the .cs edits) with every case `pass`. No program changes what it calls, in what order, or what it prints. `#:package` lines, Surl and Curl API names (types, methods, MCP tool names and argument keys) are untouched, and no recipe uses a test framework, so MSTest does not apply. Each recipe.adoc's code names still exist: the only program-defined name the prose cites is `Show` (surl-reset-keys-directory-and-zones), which is kept; `to` and `job` in the prose are a tool argument and a queue name, not locals.

## Fixes made

1. amqp-check-what-a-queue-still-holds, check-queue.cs: the local `isToolError` is a string ("yes"/"no"), but its name reads as a boolean. Renamed to `toolErrorAnswer`. Output unchanged.
2. surl-seed-every-store-for-a-demo, program.cs: the same problem with `holdsCy`, a "yes"/"no" string. Renamed to `holdsCyAnswer`. Output unchanged.

Both are local renames, each used on the next line only. The recipes were not re-run after them.

## Findings, no change needed

3. Behaviour checks that held. Each of these refactorings keeps the original dispose and call order:
   - browse-left.cs and seed-mailbox.cs (in-csharp): the `await using` CurlClient blocks became methods.
   - program.cs in mqtt-change-retained-config-mid-test-in-csharp: `Restart` disposes the first server before the second starts, as before.
   - seed-from-fixtures.cs (in-csharp): the `on-disk` start still falls through to the second `StartAsync` if the first one does not throw.
   - restore-before-each.cs: `Expect` still counts the items, then reads item 7, then lists mail, in that order.
4. http-seed-a-site-from-fixture-files-in-csharp, seed-from-fixtures.cs: `StartWithTheFolderAsDataDirectoryToo` returns `true` when the start was refused. The name says what the method does, not what the bool means. The caller's `wasRefused` makes this clear, so it is acceptable. Nit.
5. amqp-check-what-a-queue-still-holds, check-queue.cs: `shouldKeepPlaintextDefault` is true when `--allow-plaintext-auth` is left off. That is accurate but takes a second to decode. Nit.
6. mqtt-change-retained-config-mid-test-from-an-agent, program.cs: `SeedThenRestartTheBroker` reassigns the top-level `serverId` and `brokerUrl`. This is the same state change as the original inline `restart` case, now inside a local function. Acceptable.
7. The `StartHost` helper is the same in all seven MCP programs. It replaces the two inline transport blocks, keeping host names, commands, root variables and start order (surl first). `var transport = new StdioClientTransport(...)` is a correct use of `var`.
