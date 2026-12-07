// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's start_server is refused; it reads surl's exit code and message, changes the one thing
// they name, starts again, and fetches a file to show the server is up.
// Run: dotnet run program.cs [-- <case>]
//   no-certificate  https with no certificate (the default)
//   bad-option      --max-time with a value that is not a number
//   no-directory    --directory naming a folder that does not exist
//   path-in-url     a listen URL with a path
//   unknown-scheme  a scheme surl does not serve, which the agent does not know how to fix
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "no-certificate";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The first try, with one mistake in it.
string listenUrl = scenario switch
{
    "no-certificate" => "https://127.0.0.1:0",
    "path-in-url" => "http://127.0.0.1:0/site/",
    "unknown-scheme" => "htp://127.0.0.1:0",
    _ => "http://127.0.0.1:0",
};
List<string> surlOptions = scenario switch
{
    "bad-option" => ["--max-time", "soon"],
    "no-directory" => ["--directory", "sites"],
    _ => [],
};

for (int attempt = 1; ; attempt++)
{
    CallToolResult started = await StartServerAsync(surl, listenUrl, surlOptions);
    JsonElement answer = started.StructuredContent!.Value;
    if (started.IsError is not true)
    {
        string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
        Console.WriteLine($"start {attempt}: listening");
        await FetchHelloAsync(curl, serverUrl);
        return 0;
    }

    // A refusal: surl's exit code, its name, and surl's own lines.
    int exitCode = answer.GetProperty("exit_code").GetInt32();
    string exitCodeName = answer.GetProperty("exit_code_name").GetString()!;
    string surlMessage = answer.GetProperty("lines")[0].GetString()!;
    Console.WriteLine($"start {attempt}: refused, {exitCode} {exitCodeName}: {surlMessage}");
    if (attempt == 2)
    {
        Console.WriteLine("giving up after one fix");
        return exitCode;
    }

    string? fix = DescribeFix(exitCodeName, surlMessage);
    if (fix is null)
    {
        Console.WriteLine($"no fix known for {exitCodeName}: passing exit {exitCode} on");
        return exitCode;
    }

    Console.WriteLine($"fix: {fix}");
    listenUrl = ApplyFix(exitCodeName, surlMessage, surlOptions, listenUrl);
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

static async Task<CallToolResult> StartServerAsync(McpClient surl, string listenUrl, List<string> surlOptions)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = surlOptions,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
}

static async Task FetchHelloAsync(McpClient curl, string serverUrl)
{
    var request = new Dictionary<string, object?> { ["url"] = serverUrl + "hello.txt", ["timeoutSeconds"] = 10 };
    if (serverUrl.StartsWith("https:"))
    {
        request["insecure"] = true;   // a throwaway certificate nobody signed
    }

    CallToolResult fetched = await curl.CallToolAsync("transfer", request);
    string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    Console.Write($"fetched: {answer.GetProperty("statusCode")} {answer.GetProperty("body").GetProperty("content").GetString()}");
}

// One fix per code, read from surl --aihelp exit-codes; anything else is passed on.
static string? DescribeFix(string exitCodeName, string surlMessage)
{
    bool isNotANumber = surlMessage.EndsWith("expected a proper numerical parameter");
    return exitCodeName switch
    {
        "CertificateProblem" => "add --self-signed, a throwaway certificate for a test",
        "FailedInit" when isNotANumber => $"give {OptionNamed(surlMessage)} a number of seconds, 30",
        "CouldNotReadFile" => "drop --directory and serve the file from memory",
        "MalformedUrl" => "write the listen URL with no path",
        _ => null,
    };
}

// Changes the options in place and answers the listen URL for the next try.
static string ApplyFix(string exitCodeName, string surlMessage, List<string> surlOptions, string listenUrl)
{
    switch (exitCodeName)
    {
        case "CertificateProblem":
            surlOptions.Add("--self-signed");
            break;
        case "FailedInit":
            int valueIndex = surlOptions.IndexOf(OptionNamed(surlMessage)) + 1;
            surlOptions[valueIndex] = "30";
            break;
        case "CouldNotReadFile":
            surlOptions.RemoveRange(surlOptions.IndexOf("--directory"), 2);
            break;
        case "MalformedUrl":
            return new Uri(listenUrl).GetLeftPart(UriPartial.Authority);
    }

    return listenUrl;
}

// The option an exit-2 message names: "option --max-time: expected a proper numerical parameter".
static string OptionNamed(string message)
{
    return Regex.Match(message, @"option (\S+):").Groups[1].Value;
}
