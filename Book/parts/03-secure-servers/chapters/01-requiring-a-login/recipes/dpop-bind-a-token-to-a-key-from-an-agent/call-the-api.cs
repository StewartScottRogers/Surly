// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent is given a P-256 key, dpop.pem, and the access token bound to it, and calls a
// DPoP-protected API through curl-mcp's curl tool with --dpop and --oauth2-bearer. The API is a
// surl server the agent starts through surl-mcp, behind dpop-gate.py, the stand-in DPoP front on
// the port given; the agent writes surl's address into upstream.txt for the front to read.
// Run: dotnet run call-the-api.cs -- <case> <port of dpop-gate.py>
//   fetch          call the API with the key and the token (the solution)
//   challenge      the front's log of one call: the nonce challenge, then the request let through
//   verbose        what -v shows of the call, in standardError
//   proof          what the front read in the last proof
//   two-urls       two URLs in one curl call: one challenge
//   bearer         the token without --dpop
//   wrong-token    a good proof with a token surl does not hold
//   events         surl-mcp's login_judged events for a right and a wrong token
//   surl-alone     the call made to surl itself, past the front
//   key-missing    --dpop naming a file that is not there
//   key-outside    --dpop naming a key outside the folder curl-mcp is confined to
//   transfer       curl-mcp's transfer tool, which has no DPoP field
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string BoundToken = "t0ken-bound-to-a-key";

string scenario = args[0];
int gatePort = int.Parse(args[1]);
string gateUrl = $"https://127.0.0.1:{gatePort}";
string apiFileUrl = $"{gateUrl}/hello.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl over HTTPS, holding the one token: --user with an empty name makes its password a Bearer token.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", $":{BoundToken}" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the API\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string surlUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
File.WriteAllText("upstream.txt", surlUrl + "\n");

// Empty the front's log, so each scenario sees only its own requests.
await ReadGateAsync("/gate/log");

switch (scenario)
{
    case "fetch":
        PrintAnswer(await CallApiAsync(BoundToken, apiFileUrl));
        break;
    case "challenge":
        await CallApiAsync(BoundToken, apiFileUrl);
        Console.Write(await ReadGateAsync("/gate/log"));
        break;
    case "verbose":
        await ShowVerboseLinesAsync();
        break;
    case "proof":
        await CallApiAsync(BoundToken, $"{apiFileUrl}?lang=en");
        Console.Write(await ReadGateAsync("/gate/proof"));
        break;
    case "two-urls":
        PrintAnswer(await CallApiAsync(BoundToken, apiFileUrl, apiFileUrl));
        Console.Write(await ReadGateAsync("/gate/log"));
        break;
    case "bearer":
        PrintAnswer(await RunCurlAsync(["-sS", "-f", "--oauth2-bearer", BoundToken, "--cacert", "server.pem", apiFileUrl]));
        Console.Write(await ReadGateAsync("/gate/log"));
        break;
    case "wrong-token":
        PrintAnswer(await RunCurlAsync(["-sS", "-f", "--dpop", "dpop.pem", "--oauth2-bearer", "not-the-token", "--cacert", "server.pem", apiFileUrl]));
        Console.Write(await ReadGateAsync("/gate/log"));
        break;
    case "events":
        await ShowLoginEventsAsync();
        break;
    case "surl-alone":
        PrintAnswer(await RunCurlAsync(["-sS", "-f", "--dpop", "dpop.pem", "--oauth2-bearer", BoundToken, "--cacert", "server.pem", surlUrl + "hello.txt"]));
        break;
    case "key-missing":
        PrintAnswer(await RunCurlAsync(["-sS", "--dpop", "missing.pem", "--oauth2-bearer", BoundToken, "--cacert", "server.pem", apiFileUrl]));
        break;
    case "key-outside":
        PrintAnswer(await RunCurlAsync(["-sS", "--dpop", "../dpop.pem", "--oauth2-bearer", BoundToken, "--cacert", "server.pem", apiFileUrl]));
        break;
    case "transfer":
        await ShowTransferAsync();
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// The call the recipe is about: the key, the token, and the certificate to trust.
async Task<CurlAnswer> CallApiAsync(string token, params string[] urls)
{
    List<string> commandLine = ["-sS", "--dpop", "dpop.pem", "--oauth2-bearer", token, "--cacert", "server.pem", .. urls];
    return await RunCurlAsync(commandLine);
}

// -v writes both tries to standardError; the proof and the nonce change every run, so their
// lines are shown by shape.
async Task ShowVerboseLinesAsync()
{
    List<string> commandLine = ["-sS", "-v", "-o", "hello.out", "--dpop", "dpop.pem", "--oauth2-bearer", BoundToken, "--cacert", "server.pem", apiFileUrl];
    CurlAnswer answer = await RunCurlAsync(commandLine);
    Console.WriteLine($"exitCode {answer.ExitCode}");

    IEnumerable<string> linesOfInterest = answer.StandardError
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Where(line => line.StartsWith("> Authorization:")
            || line.StartsWith("> DPoP:")
            || line.StartsWith("< HTTP/")
            || line.StartsWith("< WWW-Authenticate:")
            || line.StartsWith("< DPoP-Nonce:"))
        .Select(ShowByShape);
    foreach (string line in linesOfInterest)
    {
        Console.WriteLine(line);
    }
}

static string ShowByShape(string verboseLine)
{
    bool isProof = Regex.IsMatch(verboseLine, @"^> DPoP: eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$");
    if (isProof)
    {
        return "> DPoP: (a JWT)";
    }

    bool isNonce = verboseLine.StartsWith("< DPoP-Nonce: ") && verboseLine.Length > "< DPoP-Nonce: ".Length;
    if (isNonce)
    {
        return "< DPoP-Nonce: (a nonce)";
    }

    return verboseLine;
}

// surl judges the token the front passed on as Bearer; get_events says how.
async Task ShowLoginEventsAsync()
{
    await CallApiAsync(BoundToken, apiFileUrl);
    await CallApiAsync("not-the-token", apiFileUrl);

    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = result.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement loginEvent in loginEvents.EnumerateArray())
    {
        string mechanism = loginEvent.GetProperty("mechanism").GetString()!;
        bool isAccepted = loginEvent.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"{mechanism}: {verdict}");
    }
}

// transfer sends neither token nor proof: the front's 401 comes back as an answer, not a tool error.
async Task ShowTransferAsync()
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = apiFileUrl,
        ["caFile"] = "server.pem",
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    if (!answer.RootElement.TryGetProperty("statusCode", out JsonElement statusCode))
    {
        Console.WriteLine($"tool error {YesOrNo(result.IsError is true)}: {answerText}");
        return;
    }

    IEnumerable<string> challenges = answer.RootElement
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString()!);
    Console.WriteLine($"{statusCode.GetInt32()}, tool error {YesOrNo(result.IsError is true)}");
    foreach (string challenge in challenges)
    {
        Console.WriteLine($"WWW-Authenticate: {challenge}");
    }
}

// The front's own addresses, through the curl tool: /gate/log and /gate/proof.
async Task<string> ReadGateAsync(string path)
{
    CurlAnswer answer = await RunCurlAsync(["-s", "--cacert", "server.pem", gateUrl + path]);
    return answer.StandardOutput;
}

static void PrintAnswer(CurlAnswer answer)
{
    if (answer.ExitCode is null)
    {
        Console.WriteLine($"curl not run, tool error {YesOrNo(answer.IsError)}, failure {answer.FailureKind}");
        Console.WriteLine(answer.FailureText);
        return;
    }

    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    Console.Write(answer.StandardOutput);
    foreach (string errorLine in answer.StandardError.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine($"standardError: {errorLine}");
    }
}

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code is a tool error. A call refused before curl runs answers
// no exit code, only failure, with its kind and text.
async Task<CurlAnswer> RunCurlAsync(List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    JsonElement exitCode = root.GetProperty("exitCode");
    bool hasFailure = root.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object;
    return new CurlAnswer(
        exitCode.ValueKind == JsonValueKind.Number ? exitCode.GetInt32() : null,
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true,
        hasFailure ? failure.GetProperty("kind").GetString() : null,
        hasFailure ? failure.GetProperty("text").GetString() : null);
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record CurlAnswer(int? ExitCode, string StandardOutput, string StandardError, bool IsError, string? FailureKind, string? FailureText);
