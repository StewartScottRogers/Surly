// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists a repository's tags: surl-mcp is the registry, holding demo/app under three
// tags, and curl-mcp's curl tool logs in at the token endpoint with Basic for a token scoped to
// pull the repository, then asks for the tag list with the token as a Bearer credential.
// Run: dotnet run list-tags.cs -- <case>
//   tags       a token, then the tag list (the default)
//   no-token   the tag list with no token
//   password   the tag list with the password sent as Basic
//   wrong      a wrong password at the token endpoint
//   scope      a token scoped to another repository
//   pages      the tag list two at a time, following the Link header
//   anonymous  the tag list with no token, from a registry started with --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string TagListPath = "/v2/demo/app/tags/list";
const string ManifestDigest = "sha256:267a1a95fbd5b9ea80c16d403cfb6c46dfa46b3abc615dafa13acb32e452c275";

string scenario = args.Length > 0 ? args[0] : "tags";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string registryUrl = await StartRegistryAsync();

return scenario switch
{
    "no-token" => await ShowTheChallengeWithNoTokenAsync(),
    "anonymous" => await ListTheTagsAnonymouslyAsync(),
    "password" => await ListTheTagsWithThePasswordAsBasicAsync(),
    _ => await ListTheTagsWithATokenAsync(),
};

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

// The registry: TLS with the certificate from setup, one account, and demo/app as an OCI image
// layout in memory, one manifest under three tags. Answers the registry's https:// address.
async Task<string> StartRegistryAsync()
{
    string[] login = scenario == "anonymous"
        ? ["--allow-anonymous"]
        : ["--user", "alice:s3cret"];
    string[] serverArguments = new[] { "--cert", "server.pem", "--key", "server.key" }
        .Concat(login)
        .ToArray();
    string manifestBlobName = ManifestDigest["sha256:".Length..];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "oci://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string>
        {
            ["demo/app/oci-layout"] = "{\"imageLayoutVersion\":\"1.0.0\"}",
            [$"demo/app/blobs/sha256/{manifestBlobName}"] = File.ReadAllText(Path.Combine(thisFolder, "manifest.json")),
            ["demo/app/index.json"] = ImageIndexWithTags("latest", "1.0", "1.1"),
        },
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    string addressAfterScheme = boundUrl["oci".Length..].TrimEnd('/');
    return "https" + addressAfterScheme;
}

// The index points each tag at the one manifest.
string ImageIndexWithTags(params string[] tags)
{
    IEnumerable<string> manifestEntries = tags.Select(tag =>
        $"{{\"mediaType\":\"application/vnd.oci.image.manifest.v1+json\",\"digest\":\"{ManifestDigest}\",\"size\":359,\"annotations\":{{\"org.opencontainers.image.ref.name\":\"{tag}\"}}}}");
    return "{\"schemaVersion\":2,\"mediaType\":\"application/vnd.oci.image.index.v1+json\",\"manifests\":["
        + string.Join(",", manifestEntries)
        + "]}";
}

async Task<int> ShowTheChallengeWithNoTokenAsync()
{
    RegistryAnswer refused = await GetAsync(TagListPath);
    Console.WriteLine($"{refused.Status} {refused.Headers["www-authenticate"]}");
    return 0;
}

async Task<int> ListTheTagsAnonymouslyAsync()
{
    RegistryAnswer listed = await GetAsync(TagListPath);
    ShowStatusBodyAndLink(listed);
    return 0;
}

async Task<int> ListTheTagsWithThePasswordAsBasicAsync()
{
    RegistryAnswer answer = await GetAsync(TagListPath, "-u", "alice:s3cret");
    Console.WriteLine($"{answer.Status}");
    return 0;
}

// The token: a Basic login at the token endpoint, for a token scoped to pull the repository. Then the tag
// list with the token; with pages, two at a time, following each Link header.
async Task<int> ListTheTagsWithATokenAsync()
{
    string? token = await RequestATokenAsync();
    if (token is null)
    {
        return 1;
    }

    string? nextPage = scenario == "pages" ? $"{TagListPath}?n=2" : TagListPath;
    int lastStatus = 0;
    while (nextPage is not null)
    {
        RegistryAnswer listed = await GetAsync(nextPage, "--oauth2-bearer", token);
        ShowStatusBodyAndLink(listed);
        lastStatus = listed.Status;
        nextPage = listed.Headers.TryGetValue("link", out string? link) ? link.Split('<', '>')[1] : null;
    }

    bool isListed = lastStatus == 200;
    return isListed ? 0 : 1;
}

async Task<string?> RequestATokenAsync()
{
    string scope = scenario == "scope" ? "repository:other/app:pull" : "repository:demo/app:pull";
    string credentials = scenario == "wrong" ? "alice:wrong" : "alice:s3cret";
    RegistryAnswer issued = await GetAsync($"/token?service=surl&scope={scope}", "-u", credentials);
    if (issued.Status != 200)
    {
        Console.WriteLine($"token endpoint: {issued.Status}, no token");
        return null;
    }

    using JsonDocument json = JsonDocument.Parse(issued.Body);
    string token = json.RootElement.GetProperty("token").GetString()!;
    JsonElement secondsValid = json.RootElement.GetProperty("expires_in");
    Console.WriteLine($"token endpoint: {issued.Status}, a token good for {secondsValid} s");
    return token;
}

void ShowStatusBodyAndLink(RegistryAnswer answer)
{
    Console.WriteLine($"{answer.Status} {answer.Body}");
    if (answer.Headers.TryGetValue("link", out string? link))
    {
        Console.WriteLine($"Link: {link}");
    }
}

// One GET through the curl tool, with -D - so the status line and headers come before the body
// in standardOutput; answers the status, the headers (names in lower case) and the body.
async Task<RegistryAnswer> GetAsync(string path, params string[] login)
{
    string[] curlArguments = new[] { "-s", "-S", "--cacert", "server.pem", "-D", "-" }
        .Concat(login)
        .Append(registryUrl + path)
        .ToArray();
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument result = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
    string output = result.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    int endOfHead = output.IndexOf("\r\n\r\n", StringComparison.Ordinal);
    string[] headLines = output[..endOfHead].Split("\r\n");
    int status = int.Parse(headLines[0].Split(' ')[1]);
    Dictionary<string, string> headers = headLines
        .Skip(1)
        .Select(line => line.Split(':', 2))
        .ToDictionary(nameAndValue => nameAndValue[0].ToLowerInvariant(), nameAndValue => nameAndValue[1].Trim());
    string body = output[(endOfHead + "\r\n\r\n".Length)..];
    return new RegistryAnswer(status, headers, body);
}

record RegistryAnswer(int Status, Dictionary<string, string> Headers, string Body);
