// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- SCENARIO`. Windows only: it saves the credential
// with cmdkey, in Windows Credential Manager.
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "login";

// The server, in process: one account, and hello.txt behind its login.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Accounts.Add(new SurlAccount("alice", "s3cret"));
await using SurlServer server = await SurlServer.StartAsync(options);

// The credential's name carries the server's port, so runs side by side never share one.
string credentialName = $"surly-{server.BoundUrl.Port}";
bool shouldSaveCredential = scenario != "unsaved" && scenario != "no-login";
string savedPassword = scenario == "wrong" ? "wrong" : "s3cret";
string url = $"{server.BoundUrl}hello.txt";

if (shouldSaveCredential)
{
    await RunCmdkeyAsync($"/generic:{credentialName}", "/user:alice", $"/pass:{savedPassword}");
}

try
{
    CurlRequest request = scenario switch
    {
        // Digest, and the credential's name: no user name or password anywhere in this program.
        "login" or "wrong" => DigestRequest(credentialName),
        "unsaved" => DigestRequest($"{credentialName}-unsaved"),
        // Basic, the default, sends the password in clear.
        "basic" => new CurlRequest(HttpMethod.Get, url)
        {
            ExtensionOptions = [new("user-from-keychain", credentialName)],
        },
        // The saved credential replaces the user name and password the request carries.
        "overrides" => DigestRequest(credentialName) with
        {
            Authentication = new CurlAuthenticationOptions
            {
                UserName = "bob",
                Password = "wrong",
                HttpAuthentication = HttpAuthenticationMethods.Digest,
            },
        },
        _ => new CurlRequest(HttpMethod.Get, url),
    };

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"{response.StatusCode} {response.ReasonPhrase}");
    if (response.StatusCode == 200)
    {
        Console.Write(text);
    }
}
catch (CurlException failure)
{
    Console.WriteLine($"{failure.Code}: {failure.Message}");
}
finally
{
    if (shouldSaveCredential)
    {
        await RunCmdkeyAsync($"/delete:{credentialName}");
    }
}

return 0;

CurlRequest DigestRequest(string name) =>
    new(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { HttpAuthentication = HttpAuthenticationMethods.Digest },
        ExtensionOptions = [new("user-from-keychain", name)],
    };

// cmdkey /generic:<name> /user:<user> /pass:<password> saves a credential; /delete:<name> removes it.
static async Task RunCmdkeyAsync(params string[] arguments)
{
    var startInfo = new ProcessStartInfo("cmdkey") { RedirectStandardOutput = true };
    foreach (string argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    using Process cmdkey = Process.Start(startInfo)!;
    await cmdkey.StandardOutput.ReadToEndAsync();
    await cmdkey.WaitForExitAsync();
    if (cmdkey.ExitCode != 0)
    {
        throw new InvalidOperationException($"cmdkey exited {cmdkey.ExitCode}");
    }
}
