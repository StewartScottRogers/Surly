// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent plans a client's move from FTP to SFTP from what the client really did: surl-mcp serves both
// over one store, curl-mcp's curl tool plays the old FTP job, and the agent reads the FTP commands from
// get_exchanges, tries the SFTP equivalent of each, and reports the gaps. server.pem, server.key,
// host_key and up.txt are in the folder.
// Run: dotnet run plan-move.cs -- <case>
//   plan       the job, the commands it used, a trial of each over SFTP and the gaps (the default)
//   commands   the job, then every command of each FTP exchange
//   effects    the plan, then what the SFTP trials left in the log and the old upload
//   workaround the rename gap, worked around: rm the old name first, then rename
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "plan";
bool isShowingCommands = scenario == "commands";
bool isShowingEffects = scenario == "effects";
bool isWorkingAroundGaps = scenario == "workaround";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// FTP (TLS on request) and SFTP over one in-memory store: the job's account, uploads and listings on,
// tonight's report, yesterday's upload, the job's log and a file to clear away.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "sftp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key", "--hostkey", "host_key",
        "--user", "job:s3cret", "--allow-uploads", "--list-directories",
    },
    ["files"] = new Dictionary<string, string>
    {
        ["out/report.csv"] = "region,total\r\nnorth,1200\r\n",
        ["in/upload.csv"] = "yesterday\n",
        ["in/log.txt"] = "run 1\n",
        ["in/old.csv"] = "old\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string ftpRoot = boundUrls[0];
string sftpRoot = boundUrls[1];

await RunTheOldFtpJobAsync();

List<string> commandsTheJobUsed = await ReadCommandsTheJobUsedAsync();
Console.WriteLine($"FTP commands the job used: {string.Join(", ", commandsTheJobUsed)}");
if (isShowingCommands)
{
    string uploadAfterRename = await ReadServerFileAsync("/in/upload.csv");
    Console.WriteLine($"in/upload.csv after RNTO: {uploadAfterRename.Trim()}");
    return 0;
}

// Back to the start, so each SFTP trial meets the store the job met.
await surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = serverId });

string[] sftpLogin = ["-sS", "-k", "-u", "job:s3cret"];
Dictionary<string, SftpTrial> sftpTrialByFtpCommand = DescribeSftpTrials();
List<string> commandsToTry = commandsTheJobUsed;
if (isWorkingAroundGaps)
{
    await RunCurlAsync([.. sftpLogin, "-T", "up.txt", sftpRoot + "in/upload.tmp"]);
    sftpTrialByFtpCommand["RNFR"] = new SftpTrial(
        "rm, then rename",
        [.. sftpLogin, "-Q", "rm /in/upload.csv", "-Q", "rename /in/upload.tmp /in/upload.csv", "-l", sftpRoot + "in/"],
        (exitCode, _) => exitCode == 0);
    sftpTrialByFtpCommand["MDTM"] = new SftpTrial(
        "long listing",
        [.. sftpLogin, sftpRoot + "out/"],
        (exitCode, output) => exitCode == 0 && output.TrimEnd().EndsWith(" report.csv"));
    commandsToTry = ["RNFR", "MDTM"];
}

List<string> gaps = await TryEachOverSftpAsync(commandsToTry);

if (isShowingEffects)
{
    foreach (string path in new[] { "in/log.txt", "in/upload.csv" })
    {
        string leftBehind = await ReadServerFileAsync("/" + path);
        Console.WriteLine($"{path} after SFTP: {leftBehind.Trim().Replace("\n", " / ")}");
    }
}

string gapList = gaps.Count == 0 ? "none" : string.Join(", ", gaps);
Console.WriteLine($"gaps: {gapList}");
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

// The old job, as it runs every night: one curl call per step, FTP with TLS.
async Task RunTheOldFtpJobAsync()
{
    string[] ftpsLogin = ["-sS", "--ssl-reqd", "--cacert", "server.pem", "-u", "job:s3cret"];
    await RunCurlAsync([.. ftpsLogin, "-l", ftpRoot + "out/"]);
    await RunCurlAsync([.. ftpsLogin, "-o", "report.csv", ftpRoot + "out/report.csv"]);
    await RunCurlAsync([.. ftpsLogin, "-T", "up.txt", ftpRoot + "in/upload.tmp"]);
    await RunCurlAsync([.. ftpsLogin, "-T", "up.txt", "--append", ftpRoot + "in/log.txt"]);
    await RunCurlAsync([.. ftpsLogin, "-Q", "RNFR in/upload.tmp", "-Q", "RNTO in/upload.csv", "-Q", "DELE in/old.csv", "-l", ftpRoot + "in/"]);
    await RunCurlAsync([.. ftpsLogin, "-I", ftpRoot + "out/report.csv"]);
}

// What the job really sent: the commands of every FTP exchange, less the login and session ones, each once.
async Task<List<string>> ReadCommandsTheJobUsedAsync()
{
    var sessionCommands = new HashSet<string> { "USER", "PASS", "AUTH", "PBSZ", "PROT", "PWD", "CWD", "EPSV", "PASV", "TYPE", "QUIT", "REST" };
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "ftp",
    });

    var commandsUsed = new List<string>();
    foreach (JsonElement exchange in recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray())
    {
        List<string> commands = ReadCommandsOfExchange(exchange);
        if (isShowingCommands)
        {
            Console.WriteLine(string.Join(" ", commands));
        }

        commandsUsed.AddRange(commands.Where(command => !sessionCommands.Contains(command)));
    }

    return commandsUsed
        .Distinct()
        .ToList();
}

// A file's bytes travel between the server's 150 and its next reply; the rest the client sent are commands.
static List<string> ReadCommandsOfExchange(JsonElement exchange)
{
    var commands = new List<string>();
    bool isFileDataFlowing = false;
    foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
    {
        string text = chunk.GetProperty("data").GetString()!;
        bool isSentByServer = chunk.GetProperty("direction").GetString() == "sent";
        if (isSentByServer)
        {
            isFileDataFlowing = text.StartsWith("150");
            continue;
        }

        if (isFileDataFlowing)
        {
            continue;
        }

        IEnumerable<string> commandNames = text
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(' ')[0].ToUpperInvariant());
        commands.AddRange(commandNames);
    }

    return commands;
}

// The SFTP equivalent of each command, and how to tell it worked.
Dictionary<string, SftpTrial> DescribeSftpTrials() => new()
{
    ["NLST"] = new SftpTrial("-l", [.. sftpLogin, "-l", sftpRoot + "out/"], (exitCode, output) => exitCode == 0 && output.Contains("report.csv")),
    ["RETR"] = new SftpTrial("get", [.. sftpLogin, "-o", "report.csv", sftpRoot + "out/report.csv"], (exitCode, _) => exitCode == 0),
    ["SIZE"] = new SftpTrial("long listing", [.. sftpLogin, sftpRoot + "out/"], (exitCode, output) => exitCode == 0 && output.Contains(" 26 ")),
    ["STOR"] = new SftpTrial("-T", [.. sftpLogin, "-T", "up.txt", sftpRoot + "in/upload.tmp"], (exitCode, _) => exitCode == 0),
    ["APPE"] = new SftpTrial("-T --append", [.. sftpLogin, "-T", "up.txt", "--append", sftpRoot + "in/log.txt"], (exitCode, _) => exitCode == 0),
    ["RNFR"] = new SftpTrial("rename onto an existing name", [.. sftpLogin, "-Q", "rename /in/upload.tmp /in/upload.csv", "-l", sftpRoot + "in/"], (exitCode, _) => exitCode == 0),
    ["DELE"] = new SftpTrial("rm", [.. sftpLogin, "-Q", "rm /in/old.csv", "-l", sftpRoot + "in/"], (exitCode, _) => exitCode == 0),
    ["MDTM"] = new SftpTrial("-I", [.. sftpLogin, "-I", sftpRoot + "out/report.csv"], (exitCode, output) => exitCode == 0 && output.Contains("Last-Modified")),
};

// RNTO is tried with RNFR, as one rename, so it has no trial of its own.
async Task<List<string>> TryEachOverSftpAsync(List<string> ftpCommands)
{
    var gapsFound = new List<string>();
    foreach (string command in ftpCommands.Where(command => command != "RNTO"))
    {
        SftpTrial trial = sftpTrialByFtpCommand[command];
        (int exitCode, string output, string error) = await RunCurlAsync(trial.CurlArguments);
        bool hasWorked = trial.HasWorked(exitCode, output);
        Console.WriteLine($"{command}: sftp {trial.Description}, exitCode {exitCode}, {DescribeOutcome(hasWorked, error)}");
        if (isWorkingAroundGaps && command == "MDTM")
        {
            Console.WriteLine($"  {output.TrimEnd()}");
        }

        if (!hasWorked)
        {
            gapsFound.Add(command == "RNFR" ? "RNFR/RNTO" : command);
        }
    }

    return gapsFound;
}

static string DescribeOutcome(bool hasWorked, string error)
{
    if (hasWorked)
    {
        return "works";
    }

    bool hasErrorMessage = error.Length > 0;
    return hasErrorMessage ? $"GAP: {error}" : "GAP, no Last-Modified";
}

async Task<string> ReadServerFileAsync(string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// One curl tool call: its exit code, standard output and standard error.
async Task<(int ExitCode, string StandardOutput, string StandardError)> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;

    int exitCode = root.GetProperty("exitCode").GetInt32();
    string standardOutput = root.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string standardError = root.GetProperty("standardError").GetProperty("content").GetString()!;
    return (exitCode, standardOutput, standardError.Trim());
}

// One SFTP trial of an FTP command: what it is called, the curl words, and how to tell it worked.
record SftpTrial(string Description, string[] CurlArguments, Func<int, string, bool> HasWorked);
