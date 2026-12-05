// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent resolves a test name over DNS over TLS: surl-mcp serves the zone over TLS and the service it
// names, and one call of curl-mcp's curl tool, with --dns-over-tls, looks the name up there and fetches
// the page.
// Run: dotnet run call-by-name.cs [-- case]
//   (no argument)          call api.example.test by name with curl's --dns-over-tls resolver
//   resolver-not-in-zone   the same call for old-api.example.test, a name the zone does not hold
//   resolver-untrusted     the same call without trusting the server's certificate
//   lookup                 ask for the answer with a dns:// URL, then call with --resolve
//   not-in-zone            ask for old-api.example.test
//   untrusted              ask without trusting the server's certificate
//   no-certificate         start the DNS over TLS listener with no certificate
//   self-signed            start it with --self-signed; call verifying, then with --insecure
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string which = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// DNS over TLS on one free port, with the certificate setup made unless the case says otherwise;
// the service on another.
string[] serverArgs = which switch
{
    "no-certificate" => ["--dns-transport", "tls"],
    "self-signed" => ["--self-signed", "--dns-transport", "tls"],
    _ => ["--cert", "server.pem", "--key", "server.key", "--dns-transport", "tls"],
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "dns://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = serverArgs,
    ["files"] = new Dictionary<string, string> { ["status.txt"] = "orders api: up\n" },
});
if (started.IsError == true)
{
    Console.WriteLine($"start refused: exit {started.StructuredContent!.Value.GetProperty("exit_code").GetInt32()}");
    Console.WriteLine(started.Content.OfType<TextContentBlock>().First().Text.TrimEnd());
    return 1;
}

string id = started.StructuredContent!.Value.GetProperty("server_id").GetString()!;
string dns = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
int httpPort = new Uri(started.StructuredContent!.Value.GetProperty("bound_urls")[1].GetString()!).Port;
await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
{
    ["server_id"] = id,
    ["apex"] = "example.test",
    ["zone_text"] = "$ORIGIN example.test.\n$TTL 300\n@ IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300\n@ IN NS ns1.example.test.\napi IN A 127.0.0.1\n",
});
string name = which is "not-in-zone" or "resolver-not-in-zone" ? "old-api.example.test" : "api.example.test";
string url = $"http://{name}:{httpPort}/status.txt";
string resolver = new Uri(dns).Authority;

if (which is "solution" or "resolver-not-in-zone" or "resolver-untrusted")
{
    // One call: curl looks the name up on the DNS over TLS listener, then fetches the page.
    string[] trust = which == "resolver-untrusted" ? [] : ["--cacert", "server.pem"];
    return await ByName(trust);
}

if (which == "self-signed")
{
    // No file holds the throwaway certificate, so the second call skips verification.
    await ByName([]);
    return await ByName(["--insecure"]);
}

// The lookup: a dns:// URL over TLS, trusting the test server's certificate, the answer as JSON.
string[] lookup = which == "untrusted"
    ? ["-s", "-S", "--max-time", "10", "--dns-transport", "tls", "--dns-json", dns + name]
    : ["-s", "-S", "--max-time", "10", "--dns-transport", "tls", "--cacert", "server.pem", "--dns-json", dns + name];
(int exit, string text) = await Curl(lookup);
if (exit != 0)
{
    // The error text names the platform's TLS library; the exit code is the same everywhere.
    Console.WriteLine($"lookup: curl exit {exit}");
    return 1;
}

using JsonDocument answer = JsonDocument.Parse(text);
string status = answer.RootElement.GetProperty("status").GetString()!;
string? address = answer.RootElement.GetProperty("answer").EnumerateArray()
    .Where(r => r.GetProperty("type").GetString() == "A").Select(r => r.GetProperty("data").GetProperty("address").GetString()).FirstOrDefault();
Console.WriteLine($"{name}: {status}, {address ?? "no address"}");
if (address is null)
{
    return 1;
}

// The call: the URL keeps the name; --resolve connects that name and port to the address.
(int called, string body) = await Curl("-s", "-S", "--max-time", "10", "--resolve", $"{name}:{httpPort}:{address}", url);
Console.Write($"call: curl exit {called}\n{body}");
return called == 0 ? 0 : 1;

// One curl call by name, with --dns-over-tls as its resolver.
async Task<int> ByName(string[] trust)
{
    (int code, string output) = await Curl(["-s", "-S", "--max-time", "10", "--dns-over-tls", resolver, .. trust, url]);
    Console.Write($"curl exit {code}\n{output.TrimEnd()}\n");
    return code == 0 ? 0 : 1;
}

// One curl tool call: its exit code, and its standard output, or its standard error when it failed.
async Task<(int, string)> Curl(params string[] curlArgs)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArgs });
    using JsonDocument reply = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int code = reply.RootElement.GetProperty("exitCode").GetInt32();
    return (code, reply.RootElement.GetProperty(code == 0 ? "standardOutput" : "standardError").GetProperty("content").GetString()!);
}
