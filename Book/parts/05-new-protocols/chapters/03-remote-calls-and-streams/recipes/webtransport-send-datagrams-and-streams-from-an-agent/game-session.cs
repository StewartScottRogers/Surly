// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a WebTransport server that needs a login (surl-mcp) and sends it datagrams and
// streams (curl-mcp), over the official MCP SDK.
// Run: dotnet run game-session.cs -- <case>
//   datagram    the game state as one datagram (the default)
//   uni         a log line on a one-way stream          bidi       data on a two-way stream
//   big-stream  100,000 bytes on a one-way stream
//   fits        a 1,099-byte datagram                   too-big    a 1,100-byte datagram
//   none        no login                                wrong      a wrong password, and surl's record of it
//   no-cert     start webtransport with no certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "datagram";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: WebTransport on a free UDP port, with the certificate and one account.
string[] serverArguments = scenario == "no-cert"
    ? ["--user", "player1:secret"]
    : ["--cert", "server.pem", "--key", "server.key", "--user", "player1:secret"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "webtransport://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement server = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"exit_code: {server.GetProperty("exit_code")} ({server.GetProperty("exit_code_name")})");
    Console.WriteLine(started.Content.OfType<TextContentBlock>().Single().Text);
    return 1;
}

string sessionUrl = server.GetProperty("bound_urls")[0].GetString()! + "game";

// curl-mcp: one curl command line per case, bounded at 10 seconds with -m.
string? standardInput = PayloadFromStandardInput();
List<string> curlArguments = ["-sS", "-m", "10", "--cacert", "server.pem", .. LoginArguments(), .. SendArguments()];
CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = curlArguments,
    ["stdin"] = standardInput,
});
string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
JsonElement curlAnswer = JsonDocument.Parse(answerText).RootElement;
JsonElement output = curlAnswer.GetProperty("standardOutput");
Console.WriteLine($"exitCode: {curlAnswer.GetProperty("exitCode")}");
if (standardInput is null)
{
    Console.WriteLine($"standardOutput: {output.GetProperty("content").GetString()}");
}
else
{
    Console.WriteLine($"sent {standardInput.Length} bytes, echoed {output.GetProperty("totalBytes")}");
}

Console.Write(curlAnswer.GetProperty("standardError").GetProperty("content").GetString());

if (scenario == "wrong")
{
    await PrintTheJudgedLoginAsync();
}

bool didTheToolFail = ran.IsError == true;
Console.WriteLine($"tool error: {(didTheToolFail ? "yes" : "no")}");
return didTheToolFail ? 1 : 0;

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

string[] LoginArguments() => scenario switch
{
    "none" => [],
    "wrong" => ["-u", "player1:guess"],
    _ => ["-u", "player1:secret"],
};

// The large payloads come in as curl's standard input; the others are written on the command line.
string? PayloadFromStandardInput() => scenario switch
{
    "big-stream" => new string('x', 100_000),
    "fits" => new string('x', 1099),
    "too-big" => new string('x', 1100),
    _ => null,
};

// --data-binary @- sends standard input as it is.
string[] SendArguments() => scenario switch
{
    "uni" => ["-d", "level 2 loaded", sessionUrl + "?wt=uni"],
    "bidi" => ["-d", "ping", sessionUrl],
    "big-stream" => ["--data-binary", "@-", sessionUrl + "?wt=uni"],
    "fits" or "too-big" => ["--data-binary", "@-", sessionUrl + "?wt=datagram"],
    _ => ["-d", """{"player":1,"x":3,"y":4}""", sessionUrl + "?wt=datagram"],
};

// surl-mcp: the login surl judged for the session, by account.
async Task PrintTheJudgedLoginAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = server.GetProperty("server_id").GetString(),
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement login = waited.StructuredContent!.Value.GetProperty("event");
    Console.WriteLine($"login_judged: {login.GetProperty("account")}, accepted {login.GetProperty("is_accepted")}");
}
