// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Calls a JSON-RPC 2.0 service through Curl.Api's extension option jsonrpc and checks that every
// reply matches its call by id. The service is a small HttpListener inside this program, because
// Surl.Api has no JSON-RPC server. It answers a batch last call first.
// Run: dotnet run program.cs [-- batch | single | plain | bad-params]
#:package Surly.Curl.Api@0.4.0-preview.20

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Curl.Api;
using Curl.Api.Errors;

string scenario = args.Length == 0 ? "batch" : args[0];

int port = FindFreePort();
using var listener = new HttpListener();
listener.Prefixes.Add($"http://127.0.0.1:{port}/");
listener.Start();
string? lastRequestBody = null;
string? lastReplyBody = null;
_ = Task.Run(ServeUntilStopped);

await using CurlClient client = CurlClient.Create();
string calls = scenario switch
{
    "single" => "subtract [42,23]",
    "bad-params" => "subtract [42,",
    _ => "sum [1,2,4]; !log [\"hello\"]; subtract [42,23]; nope",
};
// plain: the same kind of batch posted by hand, with no extension option, so curl does no pairing.
var request = new CurlRequest(HttpMethod.Post, $"http://127.0.0.1:{port}/rpc")
{
    ExtensionOptions = scenario == "plain" ? [] : [new("jsonrpc", calls)],
    Headers = scenario == "plain" ? [new("Content-Type", "application/json")] : [],
    Body = scenario == "plain"
        ? Encoding.UTF8.GetBytes("""[{"jsonrpc":"2.0","method":"sum","params":[1,2,4],"id":1},{"jsonrpc":"2.0","method":"subtract","params":[42,23],"id":2}]""")
        : null,
};

CurlResponse response;
try
{
    response = await client.SendAsync(request, CancellationToken.None);
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: {refusal.Message}");
    Console.WriteLine($"service was called: {lastRequestBody is not null}");
    listener.Stop();
    return 0;
}

await using Stream body = response.Body;
string answer = await new StreamReader(body).ReadToEndAsync();
Console.WriteLine($"status: {response.StatusCode}");
Console.WriteLine($"sent: {lastRequestBody}");
Console.WriteLine($"service answered: {lastReplyBody}");
if (scenario == "plain")
{
    Console.WriteLine($"received: {answer.TrimEnd()}");
    listener.Stop();
    return 0;
}

// Pair each reply with its call by id, the way a test would.
JsonArray sentCalls = ParseAsArray(lastRequestBody!);
List<JsonNode> replies = answer.Split('\n', StringSplitOptions.RemoveEmptyEntries)
    .Select(line => JsonNode.Parse(line)!).ToList();
foreach (JsonNode call in sentCalls.Where(call => call!["id"] is not null)!)
{
    JsonNode? reply = replies.SingleOrDefault(candidate => candidate["id"]!.GetValue<int>() == call!["id"]!.GetValue<int>());
    string outcome = reply is null ? "no reply"
        : reply["error"] is JsonNode error ? $"error {error["code"]} {error["message"]}"
        : $"result {reply["result"]}";
    Console.WriteLine($"{call!["method"]} (id {call["id"]}): {outcome}");
}
Console.WriteLine($"replies: {replies.Count}, ids in the order curl wrote them: {string.Join(",", replies.Select(reply => reply["id"]))}");

listener.Stop();
return 0;

static int FindFreePort()
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();
    return freePort;
}

async Task ServeUntilStopped()
{
    while (listener.IsListening)
    {
        HttpListenerContext context;
        try { context = await listener.GetContextAsync(); }
        catch (Exception) { return; }
        using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
        lastRequestBody = await reader.ReadToEndAsync();
        string reply = lastReplyBody = Answer(lastRequestBody);
        byte[] replyBytes = Encoding.UTF8.GetBytes(reply);
        context.Response.ContentType = "application/json";
        context.Response.OutputStream.Write(replyBytes);
        context.Response.Close();
    }
}

static JsonArray ParseAsArray(string json) =>
    JsonNode.Parse(json) is JsonArray array ? array : [JsonNode.Parse(json)];

// The JSON-RPC 2.0 service: methods subtract, sum and log; a batch is answered last call first.
static string Answer(string requestBody)
{
    var replies = new List<JsonNode>();
    foreach (JsonNode? call in ParseAsArray(requestBody))
    {
        JsonNode? id = call!["id"]?.DeepClone();
        JsonNode? reply = (string?)call["method"] switch
        {
            "sum" => Result(call["params"]!.AsArray().Sum(number => (int)number!), id),
            "subtract" => Result((int)call["params"]![0]! - (int)call["params"]![1]!, id),
            "log" => null,
            _ => new JsonObject { ["jsonrpc"] = "2.0", ["error"] = new JsonObject { ["code"] = -32601, ["message"] = "Method not found" }, ["id"] = id },
        };
        if (id is not null && reply is not null)
        {
            replies.Add(reply);
        }
    }

    replies.Reverse();
    return requestBody.TrimStart().StartsWith('[')
        ? new JsonArray(replies.ToArray()).ToJsonString()
        : replies.Single().ToJsonString();
}

static JsonNode Result(int value, JsonNode? id) =>
    new JsonObject { ["jsonrpc"] = "2.0", ["result"] = value, ["id"] = id };
