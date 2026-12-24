// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent logs in with NTLM through curl-mcp's curl tool to a surl-mcp server, then reads the
// server's record: the NTLM messages that crossed and the verdict on the login.
// Run: dotnet run program.cs -- <case>
//   login     --ntlm with the right password, to a server that accepts NTLM (the default)
//   wrong     --ntlm with a wrong password
//   basic     the same account without --ntlm, so curl sends Basic
//   defaults  --ntlm to a server started without --auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "login";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] serverArguments = scenario == "defaults"
    ? ["--user", "alice:s3cret"]
    : ["--user", "alice:s3cret", "--auth", "ntlm"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string fileUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

string credentials = scenario == "wrong" ? "alice:wrong" : "alice:s3cret";
string[] curlArguments = scenario == "basic"
    ? ["-sS", "-f", "-u", credentials, fileUrl]
    : ["-sS", "-f", "--ntlm", "-u", credentials, fileUrl];
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
JsonElement answer = JsonDocument.Parse(answerText).RootElement;
Console.WriteLine($"exitCode {answer.GetProperty("exitCode").GetInt32()}");
Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());

await PrintTheConversationAsync();
await PrintTheVerdictsAsync();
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

// get_exchanges holds the bytes as they crossed: each request head and each answer head, in order.
async Task PrintTheConversationAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    IEnumerable<string> heads = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Select(chunk => chunk.GetProperty("data").GetString()!)
        .Where(data => data.StartsWith("GET ") || data.StartsWith("HTTP/1.1 "));
    foreach (string head in heads)
    {
        string[] headLines = head.Split("\r\n");
        string speaker = head.StartsWith("GET ") ? "curl" : "surl";
        string firstLine = headLines[0].Replace(" HTTP/1.1", "").Replace("HTTP/1.1 ", "");
        Console.WriteLine($"{speaker}: {firstLine}{DescribeTheLoginHeaders(headLines)}");
    }
}

// The methods named in Authorization or WWW-Authenticate, and which of NTLM's three messages one carries.
static string DescribeTheLoginHeaders(string[] headLines)
{
    string[] descriptions = headLines
        .Where(line => line.StartsWith("Authorization: ") || line.StartsWith("WWW-Authenticate: "))
        .Select(line => DescribeTheMethod(line.Split(' ')))
        .Distinct()
        .ToArray();
    return descriptions.Length == 0 ? "" : $" [{string.Join(", ", descriptions)}]";
}

// An NTLM message is base64: the signature NTLMSSP and a zero byte, then the message's number.
static string DescribeTheMethod(string[] headerWords)
{
    string method = headerWords[1];
    bool carriesAnNtlmMessage = method == "NTLM" && headerWords.Length > 2;
    if (!carriesAnNtlmMessage)
    {
        return method;
    }

    byte[] message = Convert.FromBase64String(headerWords[2]);
    return $"NTLM message {message[8]}";
}

// login_judged says whether a login was checked at all, by which method, for whom, and the verdict.
async Task PrintTheVerdictsAsync()
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement logins = judged.StructuredContent!.Value.GetProperty("events");
    Console.WriteLine($"logins judged: {logins.GetArrayLength()}");
    foreach (JsonElement login in logins.EnumerateArray())
    {
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"{login.GetProperty("mechanism")} as {login.GetProperty("account")}: {verdict}");
    }
}
