// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a sensor's configuration over CoAP inside DTLS (surl-mcp) and reads it (curl-mcp),
// over the official MCP SDK.
// Run: dotnet run serve-over-dtls.cs -- <case>
//   transfer      coaps with the certificate; read it with the transfer tool (the default)
//   code          the same server; read it with curl -i for the response code
//   untrusted     the same, the certificate not trusted     plain-port   plain coap to the coaps port
//   account       an account: plain coap with curl -i       account-transfer  the same with transfer
//   password      the same with -u                          account-dtls an account: coaps with curl -i
//   anonymous     an account and --allow-anonymous          psk          an account and no certificate
//   nothing       coaps with no certificate and no account
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool isPlainCoap = scenario is "account" or "account-transfer" or "password" or "anonymous";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one resource on a free UDP port; the certificate, an account, or both, as the case says.
bool servesCertificate = !isPlainCoap && scenario is not ("psk" or "nothing");
bool hasAccount = scenario is "account" or "account-transfer" or "password" or "account-dtls" or "anonymous" or "psk";
bool allowsAnonymous = scenario == "anonymous";

var serverArguments = new List<string>();
if (servesCertificate)
{
    serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
}

if (hasAccount)
{
    serverArguments.AddRange(["--user", "alice:secret"]);
}

if (allowsAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

string listenUrl = isPlainCoap ? "coap://127.0.0.1:0" : "coaps://127.0.0.1:0";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { listenUrl },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["sensor.json"] = "{\"interval\":60}\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"exit_code: {startedServer.GetProperty("exit_code")} ({startedServer.GetProperty("exit_code_name")})");
    Console.WriteLine(TextOf(started));
    return 1;
}

string sensorUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "sensor.json";
if (scenario == "plain-port")
{
    sensorUrl = sensorUrl.Replace("coaps://", "coap://");
}

bool readsWithTransferTool = scenario is "transfer" or "account-transfer";
CallToolResult result = readsWithTransferTool
    ? await ReadWithTransferToolAsync(sensorUrl)
    : await ReadWithCurlToolAsync(sensorUrl);

bool isToolError = result.IsError == true;
string toolErrorShown = isToolError ? "yes" : "no";
Console.WriteLine($"tool error: {toolErrorShown}");
return isToolError ? 1 : 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// transfer: the request as fields; caFile trusts the certificate, timeoutSeconds bounds it.
async Task<CallToolResult> ReadWithTransferToolAsync(string url)
{
    var fields = new Dictionary<string, object?> { ["url"] = url, ["timeoutSeconds"] = 10 };
    if (!isPlainCoap)
    {
        fields["caFile"] = "server.pem";
    }

    CallToolResult transferResult = await curl.CallToolAsync("transfer", fields);
    JsonElement answer = JsonDocument.Parse(TextOf(transferResult)).RootElement;
    string failure = answer.GetProperty("failure").GetRawText();
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}, failure: {failure}");
    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd('\n');
    Console.WriteLine($"body: {body}");
    return transferResult;
}

// curl: -i writes the CoAP response code before the payload; -m 10 bounds the request.
async Task<CallToolResult> ReadWithCurlToolAsync(string url)
{
    var curlArguments = new List<string> { "-sS", "-i", "-m", "10" };
    bool trustsCertificate = scenario != "untrusted" && !isPlainCoap;
    if (trustsCertificate)
    {
        curlArguments.AddRange(["--cacert", "server.pem"]);
    }

    if (scenario == "password")
    {
        curlArguments.AddRange(["-u", "alice:secret"]);
    }

    curlArguments.Add(url);
    CallToolResult curlResult = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = JsonDocument.Parse(TextOf(curlResult)).RootElement;
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.Write(output.Replace("\r\n", "\n"));
    return curlResult;
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
