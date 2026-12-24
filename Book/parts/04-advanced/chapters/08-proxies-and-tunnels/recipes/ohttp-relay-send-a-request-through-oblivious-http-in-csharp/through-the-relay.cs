// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test sends a request through an Oblivious HTTP relay with Curl.Api and its `ohttp-relay` and
// `ohttp-keys` extension options. A Surl.Api server is the target; ohttp.py plays the gateway in front
// of it and the relay in front of the gateway, and writes one line to ohttp.log for each message it sees.
// Run: dotnet run through-the-relay.cs -- <case>
//   fetch            fetch hello.txt from surl.test through the relay (the default)
//   who-sees-what    the same, with a user agent and a secret header; print what each server logged
//   keys-from-file   fetch the key configuration once to a file, then send with the file
//   no-relay         the same request without the relay option
//   missing-file     fetch missing.txt: the status is the target's, sealed inside
//   relay-refuses    name a path the relay does not serve
//   relay-down       name a port nobody listens on
//   not-keys         give a keys file that holds no key configuration
//   no-keys-file     give a keys file that does not exist
//   head             send a HEAD request
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The target: a Surl.Api server on a free port, serving one file.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

int gatewayPort = FindFreePort();
int relayPort = FindFreePort();
int deadPort = FindFreePort();
string relayUrl = $"http://127.0.0.1:{relayPort}/relay";
string keysUrl = $"http://127.0.0.1:{gatewayPort}/ohttp-keys";

File.Delete("ohttp.log");

// Only the gateway knows surl.test: it maps the name to the Surl.Api server's address.
using Process gateway = await StartAsync("gateway", gatewayPort, "--host", $"surl.test=127.0.0.1:{server.BoundUrl.Port}");
using Process relay = await StartAsync("relay", relayPort, $"http://127.0.0.1:{gatewayPort}/gateway");
try
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { ConnectTimeout = TimeSpan.FromSeconds(20) });

    string path = scenario == "missing-file" ? "missing.txt" : "hello.txt";
    string keys = scenario switch
    {
        "not-keys" => "not-keys.txt",
        "no-keys-file" => "missing.keys",
        "keys-from-file" => await SaveKeysAsync(client, keysUrl, "gateway.keys"),
        _ => keysUrl,
    };
    string relayOption = scenario switch
    {
        "relay-refuses" => $"http://127.0.0.1:{relayPort}/nothing",
        "relay-down" => $"http://127.0.0.1:{deadPort}/relay",
        _ => relayUrl,
    };

    // The relay is two extension options: their names as `curl --extended-help` gives them, and their values.
    var request = new CurlRequest(scenario == "head" ? HttpMethod.Head : HttpMethod.Get, $"http://surl.test/{path}")
    {
        Headers = scenario == "who-sees-what" ? [new("User-Agent", "my-agent"), new("X-Secret", "s3cret")] : [],
        ExtensionOptions = scenario == "no-relay" ? [] : [new("ohttp-relay", relayOption), new("ohttp-keys", keys)],
    };
    Console.WriteLine(await FetchAsync(client, request));

    if (scenario == "who-sees-what")
    {
        foreach (string line in File.ReadAllLines("ohttp.log"))
        {
            Console.WriteLine(line);
        }
    }
}
finally
{
    // Stop only the two servers this program started, by their own process handles.
    relay.Kill(entireProcessTree: true);
    gateway.Kill(entireProcessTree: true);
}

return 0;

static async Task<string> FetchAsync(CurlClient client, CurlRequest request)
{
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{(int)response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}

// Fetches the gateway's key configuration and keeps its bytes in a file, which --ohttp-keys also takes.
static async Task<string> SaveKeysAsync(CurlClient client, string keysUrl, string file)
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, keysUrl), CancellationToken.None);
    await using Stream body = response.Body;
    await using FileStream output = File.Create(file);
    await body.CopyToAsync(output);
    return file;
}

static int FindFreePort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

// Starts ohttp.py in one role and waits for the line it prints once it listens.
static async Task<Process> StartAsync(string role, int port, params string[] more)
{
    var startInfo = new ProcessStartInfo("python3")
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    foreach (string argument in new[] { "ohttp.py", role, port.ToString() }.Concat(more))
    {
        startInfo.ArgumentList.Add(argument);
    }

    Process process = Process.Start(startInfo)!;
    string? firstLine = await process.StandardOutput.ReadLineAsync();
    if (firstLine is null || !firstLine.StartsWith("Oblivious HTTP "))
    {
        process.Kill(entireProcessTree: true);
        throw new InvalidOperationException($"the {role} wrote no listening line");
    }

    return process;
}
