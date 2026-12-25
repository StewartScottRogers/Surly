// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a login with an authorization code and PKCE, one request at a time: it starts surl
// as the identity provider, then makes the browser's request and the app's with curl-mcp's curl tool.
// Run: dotnet run program.cs -- <scenario>
//   sign-in          log alice in, exchange the code and call the API
//   wrong-password   log in with a password the provider refuses
//   wrong-redirect   ask for a redirect address the provider does not know
//   stolen-code      exchange a code with a verifier that is not the app's
//   who-logged-in    what surl's oauth2 store says of the code and the token afterwards
//   one-call         leave the whole flow to curl's --oauth2-pkce, in one tool call
#:package ModelContextProtocol.Core@2.4.0

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Where the app would listen. The agent reads the redirect and never follows it, so nothing does.
const string RedirectUri = "http://127.0.0.1:8400/callback";

string scenario = args.Length > 0 ? args[0] : "sign-in";

// Both programs are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key",
        "--user", "alice:secret",
        "--oauth2-public-client", "notes",
        "--oauth2-redirect-uri", $"notes={RedirectUri}",
        "--oauth2-user", "alice",
    },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the notes server\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The app's secret for this login; only its hash, the challenge, goes out first (RFC 7636).
string verifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

switch (scenario)
{
    case "sign-in":
        await SignInAndCallApiAsync();
        break;
    case "wrong-password":
        Redirect refused = await LogInAsync("guess", RedirectUri);
        Console.WriteLine($"{refused.Status}, error {refused.Find("error")}");
        break;
    case "wrong-redirect":
        Redirect unknown = await LogInAsync("secret", "http://127.0.0.1:8401/callback");
        Console.WriteLine($"{unknown.Status}, redirected: {(unknown.Address == "" ? "no" : "yes")}");
        break;
    case "stolen-code":
        Redirect redirect = await LogInAsync("secret", RedirectUri);
        JsonElement answer = await ExchangeAsync(redirect.Find("code"), "a-verifier-that-someone-who-saw-the-code-made-up");
        Console.WriteLine($"error {answer.GetProperty("error").GetString()}");
        break;
    case "who-logged-in":
        await SignInAndCallApiAsync();
        await ShowWhoLoggedInAsync();
        break;
    case "one-call":
        await LeaveTheFlowToCurlAsync();
        break;
    default:
        Console.WriteLine($"unknown scenario {scenario}");
        return 2;
}

return 0;

async Task SignInAndCallApiAsync()
{
    Redirect redirect = await LogInAsync("secret", RedirectUri);
    JsonElement tokens = await ExchangeAsync(redirect.Find("code"), verifier);
    string accessToken = tokens.GetProperty("access_token").GetString()!;
    CurlAnswer file = await RunCurlAsync("-sS", "--cacert", "server.pem", "--oauth2-bearer", accessToken, $"{serverUrl}hello.txt");
    Console.Write($"exitCode {file.ExitCode}: {file.StandardOutput}");
}

// What the browser does: open the authorization address and log in. surl takes the login as HTTP Basic.
async Task<Redirect> LogInAsync(string password, string redirectUri)
{
    string challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
    string address = $"{serverUrl}oauth2/authorize?response_type=code&client_id=notes&redirect_uri={Uri.EscapeDataString(redirectUri)}"
        + $"&code_challenge={challenge}&code_challenge_method=S256";
    CurlAnswer answer = await RunCurlAsync(
        "-sS", "--cacert", "server.pem", "-u", $"alice:{password}", "-w", "%{response_code} %{redirect_url}", address);
    string[] statusAndAddress = answer.StandardOutput.Split(' ', 2);
    return new Redirect(statusAndAddress[0], statusAndAddress[1]);
}

// What the app does with the code it is sent back with.
async Task<JsonElement> ExchangeAsync(string code, string codeVerifier)
{
    CurlAnswer answer = await RunCurlAsync(
        "-sS", "--cacert", "server.pem",
        "-d", "grant_type=authorization_code", "-d", "client_id=notes",
        "-d", $"code={code}", "-d", $"redirect_uri={RedirectUri}", "-d", $"code_verifier={codeVerifier}",
        $"{serverUrl}oauth2/token");
    using JsonDocument json = JsonDocument.Parse(answer.StandardOutput);
    return json.RootElement.Clone();
}

async Task ShowWhoLoggedInAsync()
{
    JsonElement codes = await RunOAuth2StoreAsync("list_codes");
    JsonElement code = codes.GetProperty("codes").EnumerateArray().Single();
    Console.WriteLine($"code: {code.GetProperty("subject").GetString()}, {code.GetProperty("state").GetString()}");

    JsonElement tokens = await RunOAuth2StoreAsync("list_tokens");
    JsonElement token = tokens.GetProperty("tokens").EnumerateArray().Single();
    Console.WriteLine($"token: {token.GetProperty("subject").GetString()}, for {token.GetProperty("client").GetString()}");
}

// The tool answers when curl ends, so the address comes back after curl has stopped waiting for it.
async Task LeaveTheFlowToCurlAsync()
{
    CurlAnswer answer = await RunCurlAsync(
        "-sS", "--max-time", "20",
        "--oauth2-pkce", $"{serverUrl}oauth2/token",
        "--oauth2-authorize-url", $"{serverUrl}oauth2/authorize",
        "--oauth2-client-id", "notes",
        "--oauth2-token-cache", "",
        "--cacert", "server.pem",
        $"{serverUrl}hello.txt");
    bool isAddressShown = answer.StandardError.Contains($"{serverUrl}oauth2/authorize?");
    Console.WriteLine($"exitCode {answer.ExitCode}, address in standardError: {(isAddressShown ? "yes" : "no")}");
}

// Runs one operation of the server's oauth2 store and gives back its result.
async Task<JsonElement> RunOAuth2StoreAsync(string operation, Dictionary<string, string>? arguments = null)
{
    CallToolResult result = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "oauth2",
        ["operation"] = operation,
        ["arguments"] = arguments ?? [],
    });
    return result.StructuredContent!.Value.GetProperty("result");
}

// curl-mcp's curl tool takes curl's own command line; a nonzero exit code is a tool error.
async Task<CurlAnswer> RunCurlAsync(params string[] commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"));
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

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

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError);

// The answer to a login: its status, and the address it sends the browser to, empty when none.
record Redirect(string Status, string Address)
{
    public string Find(string name) =>
        new Uri(Address).Query.TrimStart('?')
            .Split('&')
            .Single(field => field.StartsWith($"{name}=", StringComparison.Ordinal))[(name.Length + 1)..];
}
