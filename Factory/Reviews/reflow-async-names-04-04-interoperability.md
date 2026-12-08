<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-04-04-interoperability

Verdict: accept

1. sftp-offer-a-single-cipher-from-an-agent, offer.cs: the four local async functions are renamed with the `Async` suffix (`StartHost` to `StartHostAsync`, `FetchFile` to `FetchFileAsync`, `BytesTheServerSent` to `BytesTheServerSentAsync`), with every call site updated. Nothing else changed: no output line, tool name, argument or exit path differs, so recipe.yml's expectations still hold. The MCP tool names (`start_server`, `curl`, `get_exchanges`) and `McpClient`/`CallToolAsync` are untouched. The names follow the skill.
2. sftp-offer-a-single-cipher-in-csharp, offer.cs: `FetchFileAsAlice` becomes `FetchFileAsAliceAsync` at its one call site and its declaration. Surl and Curl API names (`SurlServer.StartAsync`, `SurlServerStartException`, `CurlRequest`, `SendAsync`), the `#:package` lines and the printed text are unchanged.
3. Both recipes, recipe.adoc: neither names any of the renamed local functions. The only method it names is `StartAsync`, which is Surl's and unchanged, so no prose edit is needed.
4. sftp-offer-a-single-cipher-from-an-agent, mcp.json: shows as modified, but the change is line endings only (CRLF). The content is identical. It is not part of the reflow and should not be committed with it.
5. sftp-offer-a-single-cipher-in-csharp, `Rogers/AppData/`: a stray empty folder tree, most likely left by a run with a split home path. It holds no files, so git does not track it. It is outside this review and has not been touched.

No fixes made. Neither recipe has MSTest code.
