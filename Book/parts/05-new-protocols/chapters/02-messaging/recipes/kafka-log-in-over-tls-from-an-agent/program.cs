// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a Kafka broker with one account over TLS or without it using surl-mcp, logs in with curl-mcp's curl
// tool, and reads the broker's log. Run: dotnet run program.cs -- <case>
//   tls            kafkas, the right password, the certificate trusted
//   tls-wrong      kafkas, a wrong password
//   tls-no-login   kafkas, no login
//   tls-untrusted  kafkas, the right password, the certificate not trusted
//   plain          kafka, the right password
//   plain-wrong    kafka, a wrong password
//   scram-256      kafka offering SCRAM-SHA-256 only, a wrong password
//   only-plain     kafka told to offer PLAIN only, the right password
//   loosened       kafka with --allow-plaintext-auth, a wrong password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args[0];
bool isTls = caseName.StartsWith("tls");
bool shouldTrustCertificate = isTls && caseName != "tls-untrusted";
bool shouldLogIn = caseName != "tls-no-login";
bool isWrongPassword = caseName is "tls-wrong" or "plain-wrong" or "scram-256" or "loosened";
bool isLoginAccepted = caseName is "tls" or "plain";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds server.pem and
// server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { isTls ? "kafkas://127.0.0.1:0" : "kafka://127.0.0.1:0" },
    ["arguments"] = ServerArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string topicUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "orders";
List<string> loginArguments = LoginArguments();

if (!isLoginAccepted)
{
    await RunCurlAsync("consume", [.. loginArguments, topicUrl]);
    return 0;
}

await RunCurlAsync("produce", [.. loginArguments, "-d", "first", topicUrl]);
await RunCurlAsync("consume", [.. loginArguments, topicUrl]);
await PrintBrokerLogAsync();
return 0;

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

// surl-mcp: one account and no loosening option unless the case names it; --auth replaces what the listener offers.
List<string> ServerArguments()
{
    var serverArguments = new List<string> { "--user", "alice:s3cret" };
    if (isTls)
    {
        serverArguments.AddRange(["--cert", "server.pem", "--key", "server.key"]);
    }

    switch (caseName)
    {
        case "scram-256":
            serverArguments.AddRange(["--auth", "SCRAM-SHA-256"]);
            break;
        case "only-plain":
            serverArguments.AddRange(["--auth", "PLAIN"]);
            break;
        case "loosened":
            serverArguments.Add("--allow-plaintext-auth");
            break;
    }

    return serverArguments;
}

// curl-mcp's curl tool takes curl's arguments, one list item each: -u is the login, --cacert the certificate to trust.
List<string> LoginArguments()
{
    var arguments = new List<string>();
    if (shouldTrustCertificate)
    {
        arguments.AddRange(["--cacert", "server.pem"]);
    }

    if (shouldLogIn)
    {
        string login = isWrongPassword ? "alice:wrong" : "alice:s3cret";
        arguments.AddRange(["-u", login]);
    }

    return arguments;
}

// surl-mcp: the broker's own record of what the login let through.
async Task PrintBrokerLogAsync()
{
    CallToolResult log = await surl.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "orders",
        ["from_offset"] = 0,
        ["limit"] = 10,
    });
    IEnumerable<string> records = log.StructuredContent!.Value
        .GetProperty("records")
        .EnumerateArray()
        .Select(record => $"{record.GetProperty("offset")}={record.GetProperty("text").GetString()}");
    Console.WriteLine($"read_log orders: {string.Join(", ", records)}");
}

// A refusal is a result of the tool, not a failure of the call: exitCode and the text of standardError. A login
// refusal's text is the broker's and is printed; a failed handshake's is the TLS library's and differs by platform.
async Task RunCurlAsync(string action, string[] curlArguments)
{
    string[] quietArguments = ["-sS", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = StreamText(answer.GetProperty("standardOutput"));
    string error = StreamText(answer.GetProperty("standardError"));
    Console.WriteLine($"curl {action}: exit {exitCode}{WhatCurlSaid(exitCode, output, error)}");
}

static string WhatCurlSaid(int exitCode, string output, string error)
{
    bool isLoginRefused = exitCode == 67;
    if (isLoginRefused)
    {
        return $" {error}";
    }

    if (output == "")
    {
        return "";
    }

    return $", {output}";
}

// A stream with nothing in it may be null, not an empty object.
static string StreamText(JsonElement stream)
{
    if (stream.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return stream.GetProperty("content").GetString()!.Trim();
}
