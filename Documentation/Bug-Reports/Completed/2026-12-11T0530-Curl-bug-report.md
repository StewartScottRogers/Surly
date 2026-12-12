# Curl bug report, 2026-12-11 05:30

Found while writing the book's batch-18 C# recipes (ADR-0023: a console, C# and agent recipe for each of the 44 curl features with no URL scheme). Package: Surly.Curl.Api 0.4.0-preview.17 (Curl 3e981616e1) from nuget.org, net10.0, win-x64. Not filed before. The earlier report of this batch is 2026-12-10T2315 (BL-6716 to BL-6718).

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | Curl.Api | A C# program cannot switch on any of Curl's extension features that have options (`curl --extended-help`, "Schemes: none"): `CurlRequest` has no member for them, and connection hooks are not wired into Curl.Api at all | High: 44 book recipes, one per feature, cannot be written in C# |

## 1. Curl.Api has no way to use the extension options

What the book's lanes found reading the package (16 tasks, 0427 to 0443, each re-checked by a second lane):

- `CurlRequest` (from `lib/net10.0/Curl.Api.xml`) has: Method, Url, Headers, EmptyHeaders, RemovedHeaders, Body, Debug, Http, Authentication, Ftp, Ssh, Mail, Tftp, Telnet, Rtsp, Dns, CustomRequest, ProtocolRecords, Network, Tls, Proxy, Progress. None carries `--graphql`, `--jsonrpc`, `--checksum`, `--npipe`, `--sse`, `--client-hints` or any other extension option.
- Transfer hooks: `CurlClient.ApplyExtensionOptions` fills the request's `ExtensionOptionValues` from `CurlRequest.Dns` alone, so a hook such as `Curl.Extension.GraphQl.GraphQlTransferHook.ActivatedBy(ExtensionOptionValues)` is never switched on from C#.
- Connection hooks: `ExtensionConnectionHookCatalogue`, where `--npipe`'s `NamedPipeConnectionHook` (and `--vm-socket`, `--wireguard`, `--masque`, `--ohttp-relay`) are registered, is used only by `Hosts/Curl/Curl.Console/CurlComposition.cs`. `CurlClient.Create` wires transfer hooks only (`ExtensionTransferHooksFor`).

The same options work on the command line and through curl-mcp's `curl` tool (it runs curl in process; each option was recognised there on 2026-12-11), so this gap is Curl.Api's alone.

Repro, a file-based C# program (`dotnet run graphql.cs`) against any HTTP server:

```csharp
#:package Surly.Curl.Api@0.4.0-preview.17
using Curl.Api;

var request = new CurlRequest(HttpMethod.Post, "http://127.0.0.1:8080/graphql");
// No member to set: --graphql "{ hello }", --graphql-variables, --graphql-operation.
// The only way is to post hand-made JSON as Body, which is the program's own JSON, not the feature:
// no variables handling, no error listing on stderr, no introspection.
```

Observed: no member, and no generic way (for example a list of extension option name and value pairs) to pass `--graphql`, `--checksum`, `--npipe` and the rest.

Expected, one of:

- a generic member, for example `CurlRequest.ExtensionOptions` (option name to value, as `curl --extended-help` lists them), that fills `ExtensionOptionValues` for transfer hooks and selects connection hooks, with the same validation and exit codes as the command line; or
- typed members per feature, as `Http`, `Dns` and `Rtsp` are today.

And `CurlClient.Create` wiring the connection hooks, as the console's `CurlComposition` does.

Book tasks that wait on this: the 44 C# recipes of batch-18 (tasks 0427 to 0470), parked until a Curl.Api release has it. Once it ships, the book re-pins and writes them.

## Filed

2026-12-11, by the Curl session: item 1 as BL-6724 (High), being worked. Planned shape: one generic `CurlRequest` member taking extension options by their command-line name and value, run through the console's own validation (same exit codes, `CURL_EXTENSIONS=0` honoured), and `CurlClient.Create` wiring the connection hooks as `CurlComposition` does; an ADR will record it. It ships in the next v0.4.0-preview tag, together with BL-6716 to BL-6718 (done on work/dark-factory); the book then re-pins and moves the 43 parked C# twins back to the backlog.
