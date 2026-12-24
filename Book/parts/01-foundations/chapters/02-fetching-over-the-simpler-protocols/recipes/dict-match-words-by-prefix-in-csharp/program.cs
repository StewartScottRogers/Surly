// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a three-word glossary over DICT with Surl.Api, lists the words that match with Curl.Api, and
// defines the first. Run: dotnet run program.cs -- m:ap:*:prefix
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text.RegularExpressions;
using Curl.Api;
using Surl.Api;

string question = args[0];

await using SurlServer server = await SurlServer.StartAsync(CreateGlossaryOptions());

// The client. A DICT URL is an ordinary GET: the path says what to ask, and the body is the whole reply.
await using CurlClient client = CurlClient.Create();

// The question first: the list of matches, or the server's refusal.
string reply = await AskAsync(client, server.BoundUrl, question);
Console.Write(reply);

// Then the pick: the first word of the list, if there is one, is defined.
Match firstMatch = Regex.Match(reply, "^surl \"(.+)\"$", RegexOptions.Multiline);
if (!firstMatch.Success)
{
    Console.WriteLine("nothing to pick");
    return 0;
}

string pickedWord = firstMatch.Groups[1].Value;
Console.WriteLine($"picked: {pickedWord}");
string definition = await AskAsync(client, server.BoundUrl, $"d:{pickedWord}");
Console.Write(definition);
return 0;

// The server, in-process, on a free port. Each file is a headword: its name the word, its bytes the definition.
static SurlServerOptions CreateGlossaryOptions()
{
    var options = new SurlServerOptions { ListenUrls = { "dict://127.0.0.1:0" } };
    options.Files["apple"] = "a round fruit\n"u8.ToArray();
    options.Files["apricot"] = "a small orange fruit\n"u8.ToArray();
    options.Files["banana"] = "a long yellow fruit\n"u8.ToArray();
    return options;
}

// DICT ends its lines with CR LF; they are printed as plain new lines.
static async Task<string> AskAsync(CurlClient client, Uri serverUrl, string path)
{
    var request = new CurlRequest(HttpMethod.Get, serverUrl + path);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var reader = new StreamReader(body);
    string replyText = await reader.ReadToEndAsync();
    return replyText.Replace("\r\n", "\n");
}
