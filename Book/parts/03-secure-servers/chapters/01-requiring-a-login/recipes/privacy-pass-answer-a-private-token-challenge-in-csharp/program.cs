// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Answers a Privacy Pass challenge through Curl.Api. Run: dotnet run program.cs -- MODE ORIGIN-PORT ISSUER-PORT
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;

string mode = args[0];
string origin = $"http://127.0.0.1:{args[1]}";
string issuer = $"http://127.0.0.1:{args[2]}";
string tokenRequestUrl = $"{issuer}/token-request";

await using CurlClient client = CurlClient.Create();

switch (mode)
{
    case "fetch":
        await PrintAsync(await SendAsync(PrivacyPassRequest("hello.txt", tokenRequestUrl)));
        break;

    case "log":
        await EmptyLogsAsync();
        await SendAsync(PrivacyPassRequest("hello.txt", tokenRequestUrl));
        Console.Write(await GetTextAsync($"{origin}/gate/log"));
        Console.Write(await GetTextAsync($"{issuer}/issuer/log"));
        break;

    case "token":
        await SendAsync(PrivacyPassRequest("hello.txt", tokenRequestUrl));
        Console.Write(await GetTextAsync($"{origin}/gate/token"));
        break;

    case "directory":
        await EmptyLogsAsync();
        await PrintAsync(await SendAsync(PrivacyPassRequest("hello.txt", $"{issuer}/")));
        Console.Write(await GetTextAsync($"{issuer}/issuer/log"));
        break;

    case "two-urls":
        await EmptyLogsAsync();
        await SendAsync(PrivacyPassRequest("hello.txt", tokenRequestUrl));
        await SendAsync(PrivacyPassRequest("hello.txt", tokenRequestUrl));
        Console.Write(await GetTextAsync($"{origin}/gate/log"));
        Console.Write(await GetTextAsync($"{issuer}/issuer/log"));
        break;

    case "open":
        await EmptyLogsAsync();
        // Only the body is printed: with the option set, the status of an answer that was never challenged
        // is sometimes 0 and its headers empty (the Curl fault in the Decisions-Inbox, 2026-12-11).
        await PrintBodyAsync(await SendAsync(PrivacyPassRequest("open/hello.txt", tokenRequestUrl)));
        Console.Write(await GetTextAsync($"{issuer}/issuer/log"));
        break;

    case "no-option":
        await PrintAsync(await SendAsync(new CurlRequest(HttpMethod.Get, $"{origin}/hello.txt")), showChallenge: true);
        break;

    case "refusing":
        await PrintRefusalAsync(PrivacyPassRequest("hello.txt", $"{issuer}/refusing"));
        break;

    case "forging":
        await PrintRefusalAsync(PrivacyPassRequest("hello.txt", $"{issuer}/forging"));
        break;

    case "unreachable":
        await PrintRefusalAsync(PrivacyPassRequest("hello.txt", $"http://127.0.0.1:{args[3]}/token-request"));
        break;

    case "not-a-url":
        await PrintRefusalAsync(PrivacyPassRequest("hello.txt", "issuer"));
        break;

    case "no-value":
        var noIssuer = new CurlRequest(HttpMethod.Get, $"{origin}/hello.txt")
        {
            ExtensionOptions = [new("privacy-pass", null)],
        };
        await PrintRefusalAsync(noIssuer);
        break;
}

return 0;

// A GET with "privacy-pass" as the extension option naming the issuer's request URL, or its origin.
CurlRequest PrivacyPassRequest(string path, string issuerUrl) =>
    new(HttpMethod.Get, $"{origin}/{path}")
    {
        ExtensionOptions = [new("privacy-pass", issuerUrl)],
    };

async Task<CurlResponse> SendAsync(CurlRequest request) =>
    await client.SendAsync(request, CancellationToken.None);

async Task<string> GetTextAsync(string url)
{
    CurlResponse response = await SendAsync(new CurlRequest(HttpMethod.Get, url));
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// Reading a log empties it, so a case that prints one starts from nothing.
async Task EmptyLogsAsync()
{
    await GetTextAsync($"{origin}/gate/log");
    await GetTextAsync($"{issuer}/issuer/log");
}

async Task PrintBodyAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    Console.Write(await new StreamReader(body).ReadToEndAsync());
}

// The status, the challenge if asked for, and the body of a 200.
async Task PrintAsync(CurlResponse response, bool showChallenge = false)
{
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    Console.Write(response.StatusCode);
    if (showChallenge)
    {
        foreach (var header in response.Headers.Where(h => h.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase)))
        {
            string challengeKind = header.Value.Split(' ')[0];
            Console.Write($" [{challengeKind}]");
        }
    }

    Console.WriteLine(response.StatusCode == 200 ? $" {text.TrimEnd()}" : "");
}

// A request curl refuses, or that fails on the way, throws a CurlException, which names the libcurl code.
async Task PrintRefusalAsync(CurlRequest request)
{
    try
    {
        await SendAsync(request);
        Console.WriteLine("sent");
    }
    catch (Curl.Api.Errors.CurlException refusal)
    {
        Console.WriteLine($"{refusal.Code}: {refusal.Message}");
    }
}
