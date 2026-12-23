// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run keys.cs -- SCENARIO`. The keys come from setup: in recipe.yml:
// host_key, deploy_a, deploy_a2 and deploy_b, each with a .pub half, and a_keys, two lines.
//   own-key (the default), second-user, a-key-as-b, b-key-as-a, second-key, second-key-as-b, unknown-user, events
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "own-key";

await using SurlServer server = await StartServerAsync();
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "own-key":
        Console.WriteLine($"deploy-a, own key: {await FetchAsUserAsync(client, server, "deploy-a", "deploy_a")}");
        break;
    case "second-user":
        Console.WriteLine($"deploy-b, own key: {await FetchAsUserAsync(client, server, "deploy-b", "deploy_b")}");
        break;
    case "a-key-as-b":
        Console.WriteLine($"deploy-b, deploy-a's key: {await FetchAsUserAsync(client, server, "deploy-b", "deploy_a")}");
        break;
    case "b-key-as-a":
        Console.WriteLine($"deploy-a, deploy-b's key: {await FetchAsUserAsync(client, server, "deploy-a", "deploy_b")}");
        break;
    case "second-key":
        Console.WriteLine($"deploy-a, second key: {await FetchAsUserAsync(client, server, "deploy-a", "deploy_a2")}");
        break;
    case "second-key-as-b":
        Console.WriteLine($"deploy-b, deploy-a's second key: {await FetchAsUserAsync(client, server, "deploy-b", "deploy_a2")}");
        break;
    case "unknown-user":
        Console.WriteLine($"deploy-c, deploy-a's key: {await FetchAsUserAsync(client, server, "deploy-c", "deploy_a")}");
        break;
    case "events":
        await FetchAsUserAsync(client, server, "deploy-a", "deploy_a");
        await FetchAsUserAsync(client, server, "deploy-b", "deploy_a");
        ShowLoginsPerUser(server);
        break;
}

return 0;

// One server, two deploy users: deploy-a has the two keys in a_keys, deploy-b the one in deploy_b.pub.
static async Task<SurlServer> StartServerAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "sftp://127.0.0.1:0" }, RecordExchanges = true };
    options.HostKeyFiles.Add("host_key");
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

    // SurlServerOptions has no property for --authorized-keys, so its words go in one at a time.
    string[] authorizedKeyArguments =
    [
        "--authorized-keys", "deploy-a:a_keys",
        "--authorized-keys", "deploy-b:deploy_b.pub",
    ];
    foreach (string argument in authorizedKeyArguments)
    {
        options.AdditionalArguments.Add(argument);
    }

    return await SurlServer.StartAsync(options);
}

// A login as user with the private key in keyFile: the file's contents, or the code that refused it.
static async Task<string> FetchAsUserAsync(CurlClient client, SurlServer server, string user, string keyFile)
{
    string fileUrl = $"{server.BoundUrl.ToString().Replace("sftp://", $"sftp://{user}@")}hello.txt";
    var request = new CurlRequest(HttpMethod.Get, fileUrl)
    {
        Ssh = new CurlSshOptions
        {
            PrivateKeyFile = keyFile,
            PublicKeyFile = keyFile + ".pub",
            AuthenticationTypes = SshAuthenticationTypes.PublicKey,
        },
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
    };

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string fileText = await new StreamReader(body).ReadToEndAsync();
        return fileText.TrimEnd();
    }
    catch (CurlException refusal)
    {
        return $"refused, {refusal.Code} ({(int)refusal.Code})";
    }
}

// A key the server refuses is only offered, never used to sign, so it leaves no login_judged event.
static void ShowLoginsPerUser(SurlServer server)
{
    List<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>()
        .ToList();

    foreach (string user in new[] { "deploy-a", "deploy-b" })
    {
        List<LoginJudgedEvent> loginsOfUser = judgedLogins
            .Where(login => login.Account == user)
            .ToList();
        string acceptingMechanisms = string.Join(", ", loginsOfUser
            .Where(login => login.IsAccepted)
            .Select(login => login.Mechanism));
        bool hasRefusedLogins = loginsOfUser.Any(login => !login.IsAccepted);
        Console.WriteLine($"{user}: accepted by [{acceptingMechanisms}], refused logins: {hasRefusedLogins}");
    }
}
