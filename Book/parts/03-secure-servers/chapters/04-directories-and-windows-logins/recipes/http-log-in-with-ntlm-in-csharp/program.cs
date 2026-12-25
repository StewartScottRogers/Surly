// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Logs in with NTLM from Curl.Api to an in-process Surl server, then prints what the client was
// answered and which logins the server judged.
// Run: dotnet run program.cs [-- <case>]
//   login      NTLM with the right password, to a server that accepts NTLM (the default)
//   wrong      NTLM with a wrong password
//   basic      the same account by Basic, to the server that accepts only NTLM
//   defaults   NTLM to a server left at its defaults
//   negotiate  NTLM to a server that accepts only Negotiate
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "login";

var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    RecordExchanges = true,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

// AuthenticationMethods is --auth. Left empty, the server accepts its defaults, and NTLM is not one of them.
bool shouldKeepTheDefaults = scenario == "defaults";
if (!shouldKeepTheDefaults)
{
    options.AuthenticationMethods.Add(scenario == "negotiate" ? "negotiate" : "ntlm");
}

await using SurlServer server = await SurlServer.StartAsync(options);

string password = scenario == "wrong" ? "wrong" : "s3cret";
HttpAuthenticationMethods method = scenario == "basic"
    ? HttpAuthenticationMethods.Basic
    : HttpAuthenticationMethods.Ntlm;

var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    Authentication = new CurlAuthenticationOptions
    {
        UserPassword = $"alice:{password}",
        HttpAuthentication = method,
    },
};
await using CurlClient client = CurlClient.Create();
CurlResponse response = await client.SendAsync(request, CancellationToken.None);
using var bodyReader = new StreamReader(response.Body);
string body = await bodyReader.ReadToEndAsync();
Console.WriteLine($"{response.StatusCode}: {body.TrimEnd()}");

PrintTheOfferedMethods();
PrintTheJudgedLogins();
return 0;

// A 401 names each method the server would accept, one WWW-Authenticate header for each.
void PrintTheOfferedMethods()
{
    IEnumerable<string> offeredMethods = response.Headers
        .Where(header => header.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value.Split(' ')[0])
        .Distinct();
    foreach (string offeredMethod in offeredMethods)
    {
        Console.WriteLine($"offered: {offeredMethod}");
    }
}

void PrintTheJudgedLogins()
{
    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .OfType<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"judged: {login.Mechanism} login as {login.Account}, {verdict}");
    }
}
