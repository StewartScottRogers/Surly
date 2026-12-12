// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test sends a GraphQL query with variables through Curl.Api and its `graphql` extension options
// to a stand-in API (gql-server.py), and fails on any error the response lists.
// Run: dotnet run query-the-api.cs -- <case>
//   query           send book.graphql with the variables {"id":"1"} and print the answer (the default)
//   unknown-field   send isbn.graphql, which asks for a field the API does not have
//   missing-book    send book.graphql with the variables {"id":"99"}
//   what-is-sent    send the query to /echo, which answers with the request it was sent
//   introspect      ask for the schema with graphql-introspect
//   not-an-object   give variables that are not a JSON object
//   missing-file    name a query file that does not exist
//   two-bodies      give graphql and jsonrpc together
#:package Surly.Curl.Api@0.4.0-preview.20

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;

string scenario = args.Length > 0 ? args[0] : "query";

int apiPort = FindFreePort();
using Process api = await StartApiAsync(apiPort);
try
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { ConnectTimeout = TimeSpan.FromSeconds(20) });

    string path = scenario == "what-is-sent" ? "echo" : "graphql";
    var request = new CurlRequest(HttpMethod.Post, $"http://127.0.0.1:{apiPort}/{path}")
    {
        ExtensionOptions = GraphQlOptionsFor(scenario),
    };

    // The feature lists each error the response reports on the process's standard error, so the
    // test listens there while the response is read, and fails if anything was listed.
    TextWriter originalError = Console.Error;
    var listing = new StringWriter();
    Console.SetError(listing);
    string outcome;
    try
    {
        outcome = await SendAsync(client, request);
    }
    finally
    {
        Console.SetError(originalError);
    }

    Console.WriteLine(outcome);

    string[] listedErrors = listing.ToString()
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Where(line => line.StartsWith("GraphQL error:"))
        .ToArray();
    foreach (string error in listedErrors)
    {
        Console.WriteLine(error);
    }

    if (listedErrors.Length > 0)
    {
        Console.WriteLine($"FAIL: the response lists {listedErrors.Length} GraphQL error(s)");
        return 1;
    }

    return outcome.StartsWith("CurlException") ? 1 : 0;
}
finally
{
    // Stop only the stand-in API this program started, by its own process handle.
    api.Kill(entireProcessTree: true);
}

// Each extension option is named as `curl --extended-help` names it: --graphql becomes "graphql".
static List<KeyValuePair<string, string?>> GraphQlOptionsFor(string scenario) => scenario switch
{
    "query" => [new("graphql", "book.graphql"), new("graphql-variables", """{"id":"1"}""")],
    "unknown-field" => [new("graphql", "isbn.graphql"), new("graphql-variables", """{"id":"1"}""")],
    "missing-book" => [new("graphql", "book.graphql"), new("graphql-variables", """{"id":"99"}""")],
    "what-is-sent" => [new("graphql", "book.graphql"), new("graphql-variables", """{"id":"1"}"""), new("graphql-operation", "BookById")],
    "introspect" => [new("graphql-introspect", null)],
    "not-an-object" => [new("graphql", "book.graphql"), new("graphql-variables", """["1"]""")],
    "missing-file" => [new("graphql", "missing.graphql")],
    "two-bodies" => [new("graphql", "book.graphql"), new("jsonrpc", "ping")],
    _ => throw new ArgumentException($"no case named {scenario}"),
};

static async Task<string> SendAsync(CurlClient client, CurlRequest request)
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

static int FindFreePort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

// Starts gql-server.py and waits until it accepts a connection.
static async Task<Process> StartApiAsync(int port)
{
    var startInfo = new ProcessStartInfo("python3") { UseShellExecute = false };
    startInfo.ArgumentList.Add("gql-server.py");
    startInfo.ArgumentList.Add(port.ToString());
    Process process = Process.Start(startInfo)!;

    for (int attempt = 0; attempt < 100; attempt++)
    {
        try
        {
            using var probe = new TcpClient();
            await probe.ConnectAsync(IPAddress.Loopback, port);
            return process;
        }
        catch (SocketException)
        {
            await Task.Delay(100);
        }
    }

    process.Kill(entireProcessTree: true);
    throw new InvalidOperationException("the stand-in API never listened");
}
