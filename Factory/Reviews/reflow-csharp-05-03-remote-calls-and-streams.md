<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-05-03-remote-calls-and-streams

Verdict: accept

I read all 16 changed programs line by line against the human-readable-csharp skill and against the code before the change. Every recipe's `verified.yml` is newer than its `.cs` files, with `status: verified` and every case `pass`. No `#:package` line changed. No Surl or Curl API name changed. No MSTest code is in this chapter. Three `recipe.adoc` files were edited (`Receive` → `ReceiveTheNextMessage`, `Text(1, "hello")` → `EncodeTextField(1, "hello")`, `Text`/`Number` → `EncodeTextField`/`EncodeNumberField`), and they match the code. Every other backticked name in the `recipe.adoc` files is still in its program, including `Ask` in mcp-start-an-mcp-server-as-a-program-in-csharp. I made no fixes. None of the findings below changes output, and editing a verified program needs a new verification run, which a reviewer lane does not do.

1. coap-watch-a-resource-change-in-csharp, `observe.cs`: `Describe` now computes `UnsignedValueAt` for every option, not only Observe (6) and Max-Age (14). For a long option such as an 8-byte ETag the shifted value overflows and is never used. The output is the same, but a reader may think every option is a number. `Describe` is also a generic name for a method of about 40 lines. Nit: `DescribeTheMessage`, with the value computed inside the two `if`s.
2. coap-watch-a-resource-change-from-an-agent, `observe.cs`: `WaitUntilTheObserverIsRegistered` asks `get_exchanges` 100 times and waits 100 times. The old loop asked once more after the last wait (101 asks). The 10-second bound is the same, and only a registration that lands in the last tenth of a second would be missed. Nit, no change needed.
3. webtransport-send-datagrams-and-streams-in-csharp, `check-the-session-login.cs`: `TlsOptions` reads `server.pem` only when the case is not `untrusted`. Before the change it was read on every run. `server.pem` is a fixture that is always present, so no output changes. Noted only because it is a change in what the program does.
4. grpc-read-a-server-stream-in-csharp, `read-a-stream.cs`: `case "stream":` declares `string replies` straight in the switch section, so it is in scope for the whole switch. It compiles and prints the same thing. Nit: braces around the section, or inline it as the `empty` case does.
5. grpc-test-a-failing-call-in-csharp `program.cs` and grpc-time-out-a-slow-call-in-csharp `time-out.cs` still name their core method `Call`, and grpc-call-with-a-proto-file-in-csharp's `ReadField` still checks the field number against a bare `2` for its default. Both are small skill nits ("name for domain intent", "no magic numbers"). Not worth a send-back.

Done well across the chapter:
- The repeated two-host MCP start-up is now one `StartHost` local function.
- Hand-written byte reversal is replaced by `BinaryPrimitives` big-endian reads and writes (identical bytes on little-endian hosts).
- Tuples are replaced by named records (`GrpcReply`, `ProtobufField`, `GrpcOutcome`, `StreamCallOutcome`, `GrpcCallOutcome`).
- Nested ternaries and dense one-line interpolations are split into named locals.
- The three-way `?:` in `DescribeTheOutcome` is now guard clauses.
- Explicit types are used wherever a method result is assigned.
