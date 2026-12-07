// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A deploy job's SSH key login is refused. An agent reads the server's login events through
// surl-mcp and says what was wrong. Run: dotnet run program.cs -- <case>
//   solution      the job signed with a key that is not the pair of the public key it offered
//   unauthorized-key  the job used a key pair the server was never given
//   no-keys       the server takes passwords only
//   unknown-user  the job logged in as a user the server has no keys for
//   same-record   a wrong key and a password the server never takes leave the same record
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The server: one user, deploy-a, with one authorized key. The agent knows this much.
string[] knownUsers = ["deploy-a"];
bool shouldTakePasswordsOnly = scenario == "no-keys";
JsonElement server = await StartServerAsync(surl, shouldTakePasswordsOnly);
string serverId = server.GetProperty("server_id").GetString()!;
string fileUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

var deployJob = new DeployJob(curl, fileUrl);
var loginRecords = new LoginRecords(surl, serverId);

switch (scenario)
{
    case "solution":
        await DiagnoseMismatchedKeyPairAsync(deployJob, loginRecords);
        break;
    case "unknown-user":
        await DiagnoseUnknownUserAsync(deployJob, loginRecords, knownUsers);
        break;
    case "unauthorized-key":
        // A key pair the server was never given.
        await ShowWhetherKeyLoginWasJudgedAsync(deployJob, loginRecords, "deploy_b", "deploy_b.pub");
        break;
    case "no-keys":
        // A server that takes passwords only, and a job that offers a key it would accept elsewhere.
        await ShowWhetherKeyLoginWasJudgedAsync(deployJob, loginRecords, "deploy_a", "deploy_a.pub");
        break;
    case "same-record":
        await CompareWrongKeyWithPasswordAsync(deployJob, loginRecords);
        break;
}

return 0;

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

// The case "no-keys" starts a server that takes passwords only, with one account.
static async Task<JsonElement> StartServerAsync(McpClient surl, bool shouldTakePasswordsOnly)
{
    string[] serverOptions = shouldTakePasswordsOnly
        ? ["--hostkey", "host_key", "--user", "deploy-a:secret"]
        : ["--hostkey", "host_key", "--authorized-keys", "deploy-a:deploy_a.pub"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
        ["arguments"] = serverOptions,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

static async Task DiagnoseMismatchedKeyPairAsync(DeployJob deployJob, LoginRecords loginRecords)
{
    await deployJob.RunAsync("job", "deploy-a", "--key", "deploy_b", "--pubkey", "deploy_a.pub");
    string jobRecord = await loginRecords.ReadAsync(exchangeId: 1);
    Console.WriteLine($"  record: {jobRecord}");

    // The agent has the key the server was given: log in with it as a control.
    await deployJob.RunAsync("control", "deploy-a", "--key", "deploy_a", "--pubkey", "deploy_a.pub");
    string controlRecord = await loginRecords.ReadAsync(exchangeId: 2);
    Console.WriteLine($"  control record: {controlRecord}");

    bool wasControlAccepted = controlRecord.Contains("publickey accepted");
    bool wasJobKeyRefused = jobRecord.Contains("publickey refused");
    string verdict = wasControlAccepted && wasJobKeyRefused
        ? "the key was offered and refused after signing: deploy-a's public key with a private key that is not its pair"
        : "not found";
    Console.WriteLine($"  verdict: {verdict}");
}

static async Task DiagnoseUnknownUserAsync(DeployJob deployJob, LoginRecords loginRecords, string[] knownUsers)
{
    await deployJob.RunAsync("job", "deploy-c", "--key", "deploy_a", "--pubkey", "deploy_a.pub");
    string jobRecord = await loginRecords.ReadAsync(exchangeId: 1);
    Console.WriteLine($"  record: {jobRecord}");

    string recordedUser = jobRecord.Split(':')[0];
    bool isKnownUser = knownUsers.Contains(recordedUser);
    string verdict = isKnownUser
        ? "the user is known"
        : $"the user is wrong: this server has authorized keys for {string.Join(", ", knownUsers)}, not {recordedUser}";
    Console.WriteLine($"  verdict: {verdict}");
}

static async Task ShowWhetherKeyLoginWasJudgedAsync(
    DeployJob deployJob, LoginRecords loginRecords, string privateKeyFile, string publicKeyFile)
{
    await deployJob.RunAsync("job", "deploy-a", "--key", privateKeyFile, "--pubkey", publicKeyFile);
    string jobRecord = await loginRecords.ReadAsync(exchangeId: 1);
    Console.WriteLine($"  record: {jobRecord}");

    bool wasKeyLoginJudged = jobRecord.Contains("publickey");
    Console.WriteLine($"  a publickey login was judged: {wasKeyLoginJudged}");
}

static async Task CompareWrongKeyWithPasswordAsync(DeployJob deployJob, LoginRecords loginRecords)
{
    await deployJob.RunAsync("wrong key", "deploy-a", "--key", "deploy_b", "--pubkey", "deploy_b.pub");
    await deployJob.RunAsync("password", "deploy-a:secret");
    string wrongKeyRecord = await loginRecords.ReadAsync(exchangeId: 1);
    string passwordRecord = await loginRecords.ReadAsync(exchangeId: 2);
    Console.WriteLine($"  record: {wrongKeyRecord}");
    Console.WriteLine($"  record: {passwordRecord}");

    bool areRecordsTheSame = wrongKeyRecord == passwordRecord;
    Console.WriteLine($"  the two records are the same: {areRecordsTheSame}");
}

// The job: curl-mcp's curl tool logs in with the options a deploy job would use and fetches a file.
// Its own answer, exit code 67 for a refused login, is all the job tells.
sealed class DeployJob(McpClient curl, string fileUrl)
{
    public async Task RunAsync(string label, string userAndPassword, params string[] keyOptions)
    {
        // A user with no password is given an empty one, so curl does not ask for it.
        bool hasPassword = userAndPassword.Contains(':');
        string login = hasPassword ? userAndPassword : userAndPassword + ":";
        string[] curlArguments = new[] { "-s", "-S", "-k", "-u", login }
            .Concat(keyOptions)
            .Append(fileUrl)
            .ToArray();

        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
        {
            ["args"] = curlArguments,
        });
        JsonElement answer = ReadJsonAnswer(result);
        int exitCode = answer.GetProperty("exitCode").GetInt32();
        Console.WriteLine($"{label}: curl exit {exitCode}{DescribeFetchedFile(answer, exitCode)}");
    }

    private static string DescribeFetchedFile(JsonElement answer, int exitCode)
    {
        if (exitCode != 0)
        {
            return "";
        }

        string fileText = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
        return ", " + fileText.Trim();
    }

    private static JsonElement ReadJsonAnswer(CallToolResult result)
    {
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        return JsonDocument.Parse(answerText).RootElement;
    }
}

// What the server recorded for one connection, as the account and each login in the order tried.
sealed class LoginRecords(McpClient surl, string serverId)
{
    // The exchange ends a moment after curl has its answer: wait for it, for at most 15 s, before reading.
    public async Task<string> ReadAsync(long exchangeId)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            JsonElement[] events = await FindEventsAsync(exchangeId);
            bool hasExchangeEnded = events.Any(e => KindOf(e) == "exchange_ended");
            bool isPastDeadline = DateTime.UtcNow > deadline;
            if (hasExchangeEnded || isPastDeadline)
            {
                return DescribeLogins(events);
            }

            await Task.Delay(100);
        }
    }

    private async Task<JsonElement[]> FindEventsAsync(long exchangeId)
    {
        CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "exchange_ended", "login_judged" },
        });
        return result.StructuredContent!.Value
            .GetProperty("events")
            .EnumerateArray()
            .Where(e => e.GetProperty("exchange_id").GetInt64() == exchangeId)
            .ToArray();
    }

    private static string DescribeLogins(JsonElement[] events)
    {
        List<JsonElement> logins = events
            .Where(e => KindOf(e) == "login_judged")
            .ToList();
        if (logins.Count == 0)
        {
            return "no login judged";
        }

        string account = logins[0].GetProperty("account").GetString()!;
        IEnumerable<string> judgements = logins.Select(DescribeJudgement);
        return $"{account}: {string.Join(", ", judgements)}";
    }

    private static string DescribeJudgement(JsonElement login)
    {
        string mechanism = login.GetProperty("mechanism").GetString()!;
        bool isAccepted = login.GetProperty("is_accepted").GetBoolean();
        string outcome = isAccepted ? "accepted" : "refused";
        return $"{mechanism} {outcome}";
    }

    private static string KindOf(JsonElement serverEvent) => serverEvent.GetProperty("kind").GetString()!;
}
