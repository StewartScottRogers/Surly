<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-05-07-reading-back-what-clients-left

Verdict: accept with fixes

Scope: the seven recipes of part 05, chapter 07. Each program's diff was read against HEAD and against the `expect.stdout` and `expect.exit` of every case in its recipe.yml. All seven `verified.yml` files are dated after the rewritten programs and read `status: verified`. No `#:package` line, Surl or Curl API name, MCP tool name, tool parameter name or curl argument changed. None of these programs uses MSTest or xUnit. No recipe.adoc names a program-local identifier (`which`, `Browse`, `Curl`, `Print` and so on), so the renames leave the prose correct.

1. All seven recipes: the edits follow the skill. Each program now has domain names (`scenario`, `serverId`, `jobsQueueUrl`, `ordersTopicUrl`, `RunCurl`, `PrintPage`) and one `StartHost` function in place of the two copied transport blocks. A `CurlRun` record replaces the anonymous tuples. Boolean names are questions (`shouldAllowAnonymous`, `hasAnyCallFailed`, `isUploadExpectedToStore`). Dense interpolations are split into named locals such as `errorShown` and `keysShown`. Output strings and the order of calls are unchanged.
2. amqp-check-what-a-queue-holds-in-process, `program.cs`: the main check now comes before the local functions. The take, the paging early return and `return holdsExactlyWhatIsExpected ? 0 : 1` happen in the same order as before. `expectedJobs = queuedJobs[1..]` replaces the old reassignment of `queued` with the same value. No change in behaviour.
3. grpc-diagnose-a-failing-call-from-an-agent, `read-status.cs`: the HTTP/2 and HPACK code is now split into `Http2HeaderReader`, `HpackDecoder` and `HpackHuffman`. Checked as equivalent:
   - The 61 names of the static table are identical, compared by script.
   - `ReadInteger`'s `do`/`while` matches the old `for` loop.
   - Each direction still gets one dynamic table.
   - The HEADERS padding and priority handling and the CONTINUATION handling are unchanged.
   - `LastValueOf(...)?.Value` on the `HeaderField` record gives `null` when a header is absent, as the old default tuple did, so `(none)` is still printed.
   - The Huffman table is now built once, not once per string. This changes only the cost, not the output.
4. mqtt5-check-a-retained-message-from-an-agent, `program.cs`: the optional-parameter `Seed(text, payloadBase64)` is now `SeedRetainedText` and `SeedRetainedBytes` over `PublishRetained`. Both send the same `publish_message` arguments as before (`payload` or `payload_base64`). The wait after each curl run is now `WaitForConnectionToEnd`, still called after the print line, and its "why" comment moved with it.
5. Fix made: rule 4 asks for digit separators. I changed `10000` to `10_000` in the `timeout_ms` argument in four files: amqp-browse-a-queue-from-an-agent `program.cs`, grpc-diagnose-a-failing-call-from-an-agent `read-status.cs`, mqtt5-check-a-retained-message-from-an-agent `program.cs` and redis-list-keys-by-pattern-from-an-agent `program.cs`. In s3-check-what-an-upload-stored-from-an-agent `program.cs`, `10000 : 2000` became `10_000 : 2_000`. The values are the same, so no output changes, and no recipe.adoc quotes the literal.
6. Not changed: amqp-browse-a-queue-from-an-agent and redis-list-keys-by-pattern-from-an-agent still loop with `while (true)` and `return` in their paging functions, as the in-process recipe does. This is a clear, flat loop that the skill allows, so it stays.
