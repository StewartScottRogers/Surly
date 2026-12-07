<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-04-04-interoperability

Verdict: accept

No fixes were made. Both programs were read against the human-readable-csharp skill and against every case in their recipe.yml; `.rel/verify-0279.log` (written 05:07, after the 05:05 edits) records both recipes verified, and the fresh `verified.yml` files are dated 05:08.

1. sftp-offer-a-single-cipher-from-an-agent, `offer.cs`: the scenario table moved unchanged into `AlgorithmArgumentsFor`; the two host starts became `StartHost(command, rootVariable)` with the same name, command and root variable each; `serverArguments` is the same word list in the same order (`--hostkey host_key --authorized-keys alice:client_key.pub` then the algorithm words). `IsError == true` became `IsError is true`, same meaning. The refusal line, the curl arguments, the chunk filter on `direction == "sent"`, base64/Latin-1 decoding, the 22-byte skip after the version line, the six name lists and every printed string are unchanged, so all eleven expected stdouts still hold. Names are domain names (`fetchedText`, `bytesTheServerSent`, `nameLists`, `PacketHeaderAndCookieLength`); the old `foreach`+`continue`+accumulator became a one-operation-per-line LINQ chain; the CBC and MAC-count checks are named booleans. MCP tool names (`start_server`, `curl`, `get_exchanges`) and their argument keys are untouched.

2. sftp-offer-a-single-cipher-in-csharp, `offer.cs`: same scenario table in `AlgorithmArgumentsFor`; `AdditionalArguments` receives the same words in the same order; the `foreach` now has braces; the caught exception is named `refusal` and prints the same `{ExitCode}: {Lines[0]}`. Surl.Api and Curl.Api names (`SurlServerOptions`, `HostKeyFiles`, `RecordExchanges`, `AdditionalArguments`, `SurlServerStartException`, `CurlRequest`, `CurlSshOptions`, `CurlTlsOptions`, `CurlTlsPeerOptions`, `VerifyPeer`, `CurlClient`, `SendAsync`, `Body`, `Exchanges`, `Sent`) are untouched, as are the `#:package` lines; there is no MSTest in either recipe.

3. sftp-offer-a-single-cipher-in-csharp, `offer.cs`: the explicit `await client.DisposeAsync()` after `await using CurlClient client` was removed; it was a double dispose. The client is still disposed (at the end of `FetchFileAsAlice`) before `server.Exchanges` is read, so the recorded exchange is complete when it is parsed; the response body is now disposed before the client rather than at the end of the server block. Output is unchanged and the recipe verifies; noted, no change.

4. Both recipes, `recipe.adoc`: the prose names no local variable the rewrite renamed; it names the API members, the MCP tools and `server.Exchanges`, all still present. The parsing description (version line, four-byte length, padding byte, message type, 16-byte cookie, six name lists, third ciphers, fifth MACs) still matches `ReadKeyExchangeNameLists`.

5. Nits, left as they are: in both programs `PrintWhatTheScenarioAsks` reads the top-level `scenario` while taking the ciphers, MACs and text as parameters; in the agent program `SelectMany(chunk => DecodeChunk(chunk))` could be the method group `SelectMany(DecodeChunk)`. Neither hurts reading.

6. sftp-offer-a-single-cipher-in-csharp: an untracked folder `Rogers/AppData/` (dated 2026-11-20) sits in the recipe folder. It predates this reflow and is not part of it; it was left alone and should be removed by whoever owns the folder.
