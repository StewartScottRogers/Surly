// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an S3 server that cuts every connection after 1,500,000 bytes through surl-mcp, fetches
// an object in byte ranges with curl-mcp's curl tool, and after a cut asks only for the bytes it is
// missing. server.pem and server.key are in the folder.
// Run: dotnet run program.cs -- <case>
//   range    bytes 0-1999999, cut and resumed (the default)
//   whole    both halves of the object, joined and compared with it
//   short    a range of 1,000,000 bytes, under the cut
//   refused  a range signed with a wrong secret
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "range";
const int MostTries = 5;

// big.bin, in the bucket media of the folder the server will serve: 4,000,000 random bytes.
string thisFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory(Path.Combine("store", "media"));
Directory.CreateDirectory("dl");
byte[] wholeObject = RandomNumberGenerator.GetBytes(4_000_000);
File.WriteAllBytes(Path.Combine("store", "media", "big.bin"), wholeObject);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string serverId, int port) = await StartTheBucketServerAsync();
string secret = scenario == "refused" ? "wrong" : "s3cret";
int cutConnections = 0;

switch (scenario)
{
    case "whole":
        await FetchBothHalvesAsync();
        break;
    case "short":
        await GetRangeAsync(1_000_000, 1_999_999, "dl/mid");
        break;
    default:
        await FetchTheFirstHalfAsync();
        await ShowTheCutsTheServerCountedAsync();
        break;
}

return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = thisFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The bucket server: TLS, one account, and every connection closed cleanly once 1,500,000 bytes have gone out on it.
async Task<(string ServerId, int Port)> StartTheBucketServerAsync()
{
    string[] serverArguments =
    [
        "--directory", "store",
        "--cert", "server.pem",
        "--key", "server.key",
        "--user", "AKIAIOSFODNN7EXAMPLE:s3cret",
        "--fault", "drop;after-bytes=1500000;close=graceful",
    ];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    JsonElement answer = started.StructuredContent!.Value;
    string id = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (id, boundUrl.Port);
}

async Task FetchBothHalvesAsync()
{
    // The second half is fetched only when the first arrived whole.
    bool areBothHalvesWhole = await GetRangeAsync(0, 1_999_999, "dl/part0")
        && await GetRangeAsync(2_000_000, 3_999_999, "dl/part1");
    byte[] joined = [.. File.ReadAllBytes("dl/part0"), .. File.ReadAllBytes("dl/part1")];
    bool isTheWholeObject = areBothHalvesWhole && joined.AsSpan().SequenceEqual(wholeObject);
    Console.WriteLine($"object whole: {YesOrNo(isTheWholeObject)}");
}

async Task FetchTheFirstHalfAsync()
{
    bool isWhole = await GetRangeAsync(0, 1_999_999, "dl/part0");
    if (!isWhole)
    {
        return;
    }

    byte[] firstHalf = File.ReadAllBytes("dl/part0");
    bool isTheObjectsFirstHalf = firstHalf.AsSpan().SequenceEqual(wholeObject.AsSpan(0, 2_000_000));
    Console.WriteLine($"matches the object: {YesOrNo(isTheObjectsFirstHalf)}");
}

// surl-mcp get_events: the server's own account, one fault_applied event for each cut connection.
async Task ShowTheCutsTheServerCountedAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    List<string?> faultKinds = events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(e => e.GetProperty("fault_kind").GetString())
        .ToList();
    string distinctKinds = string.Join(",", faultKinds.Distinct());
    Console.WriteLine($"fault_applied events: {faultKinds.Count} for {cutConnections} cut connections, kinds: {distinctKinds}");
}

// The downloader: bytes first..last into the file. Each try is one curl tool call with -r, written to a
// file of its own and appended; after a try that ends short, the next asks only for the bytes after those
// the file holds; at most 5 tries. An error status (-f makes it exit 22) is not a cut: it stops there.
async Task<bool> GetRangeAsync(long first, long last, string file)
{
    string tryFile = file + ".try";
    File.WriteAllBytes(file, []);
    long bytesFetched = 0;
    for (int tryNumber = 0; tryNumber < MostTries; tryNumber++)
    {
        long from = first + new FileInfo(file).Length;
        if (from > last)
        {
            break;
        }

        (int exitCode, string report) = await FetchOnceAsync(from, last, tryFile);
        Console.WriteLine($"bytes={from}-{last}: {report}, exitCode {exitCode}");
        bool isErrorStatus = report.StartsWith('4') || report.StartsWith('5');
        if (isErrorStatus)
        {
            return false;
        }

        if (exitCode != 0)
        {
            cutConnections++;
        }

        bytesFetched += long.Parse(report.Split(' ')[1]);
        AppendAndDelete(tryFile, file);
    }

    bool isWhole = first + new FileInfo(file).Length > last;
    string outcome = isWhole ? $"fetched {bytesFetched} bytes for a range of {last - first + 1}" : "gave up";
    Console.WriteLine(outcome);
    return isWhole;
}

// One try: curl's exit code, and what -w reports, the status and the bytes downloaded.
async Task<(int ExitCode, string Report)> FetchOnceAsync(long from, long last, string tryFile)
{
    string[] curlArguments =
    [
        "-s", "-f", "--max-time", "30",
        "--cacert", "server.pem",
        "--connect-to", $"::127.0.0.1:{port}",
        "--aws-sigv4", "aws:amz:us-east-1:s3",
        "-u", $"AKIAIOSFODNN7EXAMPLE:{secret}",
        "-r", $"{from}-{last}",
        "-o", tryFile,
        "-w", "%{http_code} %{size_download}",
        "https://media.s3.us-east-1.amazonaws.com/big.bin",
    ];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement run = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = run.GetProperty("exitCode").GetInt32();
    string report = run.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, report);
}

// A cut try may leave no file at all.
void AppendAndDelete(string tryFile, string file)
{
    if (!File.Exists(tryFile))
    {
        return;
    }

    using (var destination = new FileStream(file, FileMode.Append))
    {
        destination.Write(File.ReadAllBytes(tryFile));
    }

    File.Delete(tryFile);
}

string YesOrNo(bool answer) => answer ? "yes" : "no";
