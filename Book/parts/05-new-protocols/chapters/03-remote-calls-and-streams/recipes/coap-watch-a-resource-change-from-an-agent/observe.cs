// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a gateway's CoAP observation: surl-mcp serves thermostat.txt over CoAP and HTTP, one curl tool
// call observes it with --coap-observe while another replaces the file, and the agent reads what the observer
// was sent.
// Run: dotnet run observe.cs -- <case>
//   coap        replace the file with a CoAP PUT (the default)
//   http        replace it with an HTTP PUT
//   put_file    replace it with surl-mcp's put_file
//   delete      delete it with a CoAP DELETE
//   no-uploads  the same CoAP PUT to a server without --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string changeMethod = args.Length > 0 ? args[0] : "coap";
bool shouldAllowUploads = changeMethod != "no-uploads";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// CoAP and HTTP over one store holding thermostat.txt; clients with no login may write.
string[] serverArguments = shouldAllowUploads
    ? ["--allow-anonymous", "--allow-uploads"]
    : ["--allow-anonymous"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "coap://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["thermostat.txt"] = "setpoint=68" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string coapUrl = boundUrls[0].GetString()! + "thermostat.txt";
string httpUrl = boundUrls[1].GetString()! + "thermostat.txt";

// The gateway: a curl call that observes for at most 6 seconds. It runs while the agent goes on.
Task<CallToolResult> gatewayCall = curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-s", "-m", "6", "--coap-observe", coapUrl },
}).AsTask();

await WaitUntilTheObserverIsRegisteredAsync();

// The file is replaced, or deleted, by another client.
if (changeMethod == "put_file")
{
    await ReplaceWithPutFileAsync();
}
else
{
    await ChangeWithCurlAsync();
}

// What the gateway was sent, a line per representation, and how its curl ended.
JsonElement gatewayAnswer = CurlAnswerOf(await gatewayCall);
Console.Write(gatewayAnswer.GetProperty("standardOutput").GetProperty("content").GetString());
Console.WriteLine($"gateway exit {gatewayAnswer.GetProperty("exitCode").GetInt32()}");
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

// The observer is registered once the server has answered its exchange; wait for that, a tenth of a second at a time.
async Task WaitUntilTheObserverIsRegisteredAsync()
{
    for (int attempt = 0; attempt < 100; attempt++)
    {
        if (await HasTheServerAnsweredTheObserverAsync())
        {
            return;
        }

        await Task.Delay(100);
    }
}

// get_exchanges records what crossed the wire; the CoAP exchange has a sent chunk once the registration is answered.
async Task<bool> HasTheServerAnsweredTheObserverAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "coap",
    });
    return result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Any(HasASentChunk);
}

static bool HasASentChunk(JsonElement exchange) =>
    exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Any(chunk => chunk.GetProperty("direction").GetString() == "sent");

async Task ReplaceWithPutFileAsync()
{
    CallToolResult result = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/thermostat.txt",
        ["text"] = "setpoint=70",
    });
    if (result.IsError == true)
    {
        throw new InvalidOperationException("put_file failed");
    }

    Console.WriteLine("put_file done");
}

async Task ChangeWithCurlAsync()
{
    string[] changeArguments = changeMethod switch
    {
        "http" => ["-s", "-S", "-T", "new.txt", "-w", "%{http_code}", httpUrl],
        "delete" => ["-s", "-S", "-i", "-X", "DELETE", coapUrl],
        _ => ["-s", "-S", "-i", "-X", "PUT", "-d", "@new.txt", coapUrl],
    };
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = changeArguments,
    });
    string output = CurlAnswerOf(result).GetProperty("standardOutput").GetProperty("content").GetString()!;
    string firstLine = output.Split('\r', '\n')[0];
    Console.WriteLine($"change answered {firstLine}");
}

// curl-mcp answers in text, as JSON, also when curl's exit is not 0.
static JsonElement CurlAnswerOf(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
