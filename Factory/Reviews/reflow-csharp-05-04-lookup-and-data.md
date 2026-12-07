<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-05-04-lookup-and-data

Verdict: accept

1. All recipes, behaviour. Eleven of the thirteen programs changed. Each changed recipe's `verified.yml` was written after its program was last edited (programs 07:57 to 07:59, verified 08:10 to 08:12 on 2026-12-07), and all thirteen say `status: verified` with every case passing on Windows. Read side by side with the old programs, every printed line, exit code and argument order is unchanged. The cases that needed tracing:
   - `dns-transfer-a-whole-zone-from-an-agent/program.cs`: the old `last` (the add_dns_zone result, then the curl result) is now `transfer`.
   - `dns-resolve-names-over-tls-from-an-agent/call-by-name.cs`: `--cacert` stays in the same place in the lookup.
   - `redis-expire-a-key-from-an-agent/program.cs`: `DescribeReply` gives the same result as the old nested ternary.
   - `redis-keep-keys-apart-in-databases-in-csharp/program.cs`: `shouldLogIn` is the negation of the old `noLogin`.
   - `dns-resolve-names-over-tls-in-csharp/call-by-name.cs`: client and server are still disposed in the same order.
2. All recipes, APIs and packages. No `#:package` line, `using` directive, Surl or Curl API name, or MCP tool or argument name changed. None of these programs use MSTest.
3. All recipes, recipe.adoc. Every backticked identifier in each changed recipe's `recipe.adoc` that the old program used is still in the new one. The prose names tool fields and API members, not the renamed locals and helpers (`which`, `Curl`, `Show`, `ByName` and so on), so it needs no change.
4. dns-add-a-zone-from-an-agent (`zones.cs`) and dns-read-answers-as-json-in-csharp (`program.cs`) were not changed. Both already follow the skill: explicit types, guard clauses, named helpers, intent-named booleans. dns-read-answers-as-json-from-an-agent/`program.cs` changed only to pull `exitCode` and `status` into named locals before the output line. That is right.
5. Nit, not fixed: method naming is inconsistent across the chapter. `dns-seed-zones-for-a-test-class/zone-fixture.cs` (`LookUp`) and `dns-resolve-names-over-tls-in-csharp/call-by-name.cs` (`TryLookUp`) use the verb. `dns-add-a-zone-from-an-agent/zones.cs` and `dns-read-answers-as-json-from-an-agent/program.cs` keep the noun form, `Lookup` and `LookupWithTransfer`. The verb is better for a method; aligning them in a later pass is optional.
6. Nit, not fixed: a few negations remain where the skill prefers a pattern or a positively named boolean:
   - `!scenario.StartsWith("refused-by-default")` in both dns-transfer-a-whole-zone programs
   - `if (!wantsTextAnswer)` in `dns-transfer-a-whole-zone-from-an-agent/program.cs`
   - `if (!address.Success)` in `dns-seed-zones-for-a-test-class/zone-fixture.cs`

   Each reads plainly. They were left as they are so the programs stay byte-identical to what was verified.
7. Nit, not fixed, and older than the reflow: `JsonDocument.Parse(...).RootElement` without `using` in `dns-transfer-a-whole-zone-from-an-agent/program.cs`, `redis-expire-a-key-from-an-agent/program.cs` and `redis-keep-keys-apart-in-databases-from-an-agent/program.cs`. The reflow did not add this, and it has no effect in a short-lived program.

No fixes were made.
