// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches by host name with every name looked up over Oblivious DoH: surl-mcp serves the
// zone over DNS and the service beside it, odoh.py plays the proxy and the target in front of that
// DNS, and curl-mcp's curl tool, with --odoh-proxy and --odoh-target, looks the names up through
// the pair. When a lookup fails, the program reports which hop curl named.
// Run: dotnet run look-up-over-oblivious-doh.cs -- <case> <proxy port> <target port> <HTTPS target port> <unused port>
//   solution          fetch api.example.test through the proxy and the target (the default)
//   who-sees-what     the same fetch, then what the proxy and the target wrote in odoh.log
//   every-name        fetch api.example.test and docs.example.test in one call
//   no-odoh           fetch api.example.test with neither option
//   name-not-in-zone  fetch old-api.example.test, a name the zone does not hold
//   proxy-down        name a proxy nobody answers at
//   target-down       name a target nobody answers at
//   https-target      name the HTTPS target and trust its certificate with --cacert
//   https-untrusted   name the HTTPS target without --cacert
//   proxy-alone       give --odoh-proxy without --odoh-target
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
string proxyPort = args.Length > 1 ? args[1] : "8081";
string targetPort = args.Length > 2 ? args[2] : "8082";
string httpsTargetPort = args.Length > 3 ? args[3] : "8083";
string unusedPort = args.Length > 4 ? args[4] : "8084";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: the zone over DNS and the service, each on a port the system picks.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "dns://127.0.0.1:0", "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["status.txt"] = "orders api: up\n",
        ["docs.txt"] = "orders docs: v2\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string dnsServer = new Uri(boundUrls[0].GetString()!).Authority;
int httpPort = new Uri(boundUrls[1].GetString()!).Port;

const string Zone =
    "$ORIGIN example.test.\n" +
    "$TTL 300\n" +
    "@ IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300\n" +
    "@ IN NS ns1.example.test.\n" +
    "api IN A 127.0.0.1\n" +
    "docs IN A 127.0.0.1\n";

await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["apex"] = "example.test",
    ["zone_text"] = Zone,
});

// odoh.py: two targets that ask surl's DNS, one over HTTP and one over HTTPS, and the proxy.
using Process target = await StartOdohServerAsync(["target", targetPort, dnsServer]);
using Process httpsTarget = await StartOdohServerAsync(
    ["target", httpsTargetPort, dnsServer, "--tls", "server.pem", "server.key"]);
using Process proxy = await StartOdohServerAsync(
    ["proxy", proxyPort, "--https", $"127.0.0.1:{httpsTargetPort}", "--cacert", "server.pem"]);
try
{
    int logLinesBefore = ReadLogLines().Length;
    CurlRun run = await RunCurlAsync(ArgumentsForScenario());
    Console.WriteLine($"curl exit {run.ExitCode}");
    if (run.ExitCode != 0)
    {
        Console.WriteLine($"failed hop: {FailedHopIn(run.Output)}");
    }

    bool isLogWanted = scenario == "who-sees-what" && run.ExitCode == 0;
    string output = isLogWanted ? string.Join("\n", ReadLogLines().Skip(logLinesBefore)) : run.Output;
    Console.WriteLine(output.TrimEnd());
    return run.ExitCode == 0 ? 0 : 1;
}
finally
{
    // Stop only the three servers this program started, by their own process handles.
    proxy.Kill(entireProcessTree: true);
    httpsTarget.Kill(entireProcessTree: true);
    target.Kill(entireProcessTree: true);
}

// curl-mcp's transfer has no field for Oblivious DoH, so the curl tool takes curl's own options.
string[] ArgumentsForScenario()
{
    string proxyUrl = $"http://127.0.0.1:{proxyPort}/proxy";
    string targetUrl = $"http://127.0.0.1:{targetPort}/dns-query";
    string httpsTargetUrl = $"https://127.0.0.1:{httpsTargetPort}/dns-query";
    string nobodyUrl = $"http://127.0.0.1:{unusedPort}";
    string statusUrl = $"http://api.example.test:{httpPort}/status.txt";
    string[] commonArguments = ["-s", "-S", "--max-time", "10"];

    return scenario switch
    {
        "every-name" =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, "--odoh-target", targetUrl,
             statusUrl, $"http://docs.example.test:{httpPort}/docs.txt"],
        "no-odoh" =>
            [.. commonArguments, statusUrl],
        "name-not-in-zone" =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, "--odoh-target", targetUrl,
             $"http://old-api.example.test:{httpPort}/status.txt"],
        "proxy-down" =>
            [.. commonArguments, "--odoh-proxy", $"{nobodyUrl}/proxy", "--odoh-target", targetUrl, statusUrl],
        "target-down" =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, "--odoh-target", $"{nobodyUrl}/dns-query", statusUrl],
        "https-target" =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, "--odoh-target", httpsTargetUrl,
             "--cacert", "server.pem", statusUrl],
        "https-untrusted" =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, "--odoh-target", httpsTargetUrl, statusUrl],
        "proxy-alone" =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, statusUrl],
        _ =>
            [.. commonArguments, "--odoh-proxy", proxyUrl, "--odoh-target", targetUrl, statusUrl],
    };
}

// curl names the hop in brackets after "Could not resolve host"; a failure with no bracket names none.
static string FailedHopIn(string standardError)
{
    Match namedHop = Regex.Match(standardError, @"\(Oblivious DoH (?<hop>proxy|target) (?<reason>[^)]+)\)");
    if (!namedHop.Success)
    {
        return "none named";
    }

    return $"{namedHop.Groups["hop"].Value}, {namedHop.Groups["reason"].Value}";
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

// odoh.py writes one "Oblivious DoH ... on" line once it listens; nothing is sent before that line.
static async Task<Process> StartOdohServerAsync(string[] odohArguments)
{
    var startInfo = new ProcessStartInfo("python3", ["odoh.py", .. odohArguments])
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    Process server = Process.Start(startInfo)!;
    string? firstLine = await server.StandardOutput.ReadLineAsync();
    if (firstLine is null)
    {
        Console.WriteLine($"odoh.py {odohArguments[0]} ended without listening");
    }

    return server;
}

// One curl tool call: its exit code, and its standard output, or its standard error when it failed.
async Task<CurlRun> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument reply = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = reply.RootElement.GetProperty("exitCode").GetInt32();
    bool hasSucceeded = exitCode == 0;
    string outputStream = hasSucceeded ? "standardOutput" : "standardError";
    string output = reply.RootElement
        .GetProperty(outputStream)
        .GetProperty("content")
        .GetString()!;
    return new CurlRun(exitCode, output.Replace("\r\n", "\n"));
}

static string[] ReadLogLines()
{
    bool hasLog = File.Exists("odoh.log");
    return hasLog ? File.ReadAllLines("odoh.log") : [];
}

record CurlRun(int ExitCode, string Output);
