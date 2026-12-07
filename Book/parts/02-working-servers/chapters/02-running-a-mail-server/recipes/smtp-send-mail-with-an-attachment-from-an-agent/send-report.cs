// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent mails a report as an attachment and checks it survived: surl-mcp runs the mail server,
// curl-mcp's curl tool builds the message from -F parts and sends it, and read_message gives the
// stored message, whose attachment the agent decodes and compares with the file.
// Run: dotnet run send-report.cs -- <case>
//   check    send, then decode the attachment and compare it with report.csv (the default)
//   top      the same send, then the message's own header
//   parts    the same send, then each part's header
//   as-is    the report attached with no type= or encoder=, then each part's header
//   missing  the report attached from a file that is not there
//   unsent   the same, then what the server recorded of it
//   trace    the send, then the names of the header lines in the stored message, in order
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "check";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;

using JsonDocument answer = await SendReportAsync(ChooseFilePart(caseName));
JsonElement curlAnswer = answer.RootElement;
int exitCode = curlAnswer.GetProperty("exitCode").GetInt32();
if (exitCode != 0)
{
    string errorLine = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"curl exit {exitCode}: {errorLine}");
    if (caseName == "unsent")
    {
        await ReportExchangesRecordedAsync();
    }

    return 0;
}

Console.WriteLine($"curl exit 0, reply {curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()}");

// Delivery is asynchronous: wait for Ann's, with a bound, then read the stored message.
bool hasArrived = await WaitForAnnsDeliveryAsync();
if (!hasArrived)
{
    Console.WriteLine("no delivery to ann@example.com within 10 s");
    return 1;
}

string messageText = await ReadAnnsMessageAsync();
string topHeader = ReadTopHeader(messageText);
List<MimePart> parts = SplitIntoParts(messageText, topHeader);

switch (caseName)
{
    case "top":
        PrintTopHeaderLines(topHeader);
        break;
    case "trace":
        PrintFieldNames(topHeader);
        break;
    case "parts" or "as-is":
        PrintPartHeaders(parts);
        break;
    default:
        CheckAttachmentIsTheFile(parts, Path.Combine(workingFolder, "report.csv"));
        break;
}

return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string root)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    });
    return await McpClient.CreateAsync(transport);
}

// The -F part for the file: @ names it, type= its content type, encoder= its transfer encoding.
static string ChooseFilePart(string caseName) => caseName switch
{
    "as-is" => "=@report.csv",
    "missing" or "unsent" => "=@nosuch.csv;type=text/csv;encoder=base64",
    _ => "=@report.csv;type=text/csv;encoder=base64",
};

// The send: one -F for the text and one for the file, the headers with -H.
async Task<JsonDocument> SendReportAsync(string filePart)
{
    string[] curlArguments =
    [
        "-s", "-S", "-u", "app@example.com:apppass", "--mail-from", "app@example.com", "--mail-rcpt", "ann@example.com",
        "-H", "Subject: Nightly build report", "-H", "From: app@example.com", "-H", "To: ann@example.com",
        "-F", "=The nightly build report is attached.", "-F", filePart, "-w", "%{response_code}", smtpUrl + "example.com",
    ];
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = sent.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText);
}

// No exchange ends within two seconds, and the server has recorded none.
async Task ReportExchangesRecordedAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 2000,
    });
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    int exchangeCount = recorded.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength();
    Console.WriteLine($"exchanges recorded: {exchangeCount}");
}

async Task<bool> WaitForAnnsDeliveryAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = "ann@example.com",
        ["timeout_ms"] = 10000,
    });
    bool hasTimedOut = waited.StructuredContent!.Value.TryGetProperty("timed_out", out _);
    return !hasTimedOut;
}

async Task<string> ReadAnnsMessageAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// The MIME parts: the message's header names the boundary; each part is a header, a blank line and a body.
static string ReadTopHeader(string messageText) => messageText[..messageText.IndexOf("\r\n\r\n")];

static List<MimePart> SplitIntoParts(string messageText, string topHeader)
{
    string boundary = Regex.Match(topHeader, "boundary=\"?([^\"\r\n;]+)").Groups[1].Value;
    string body = messageText[(topHeader.Length + 4)..];
    return body
        .Split("--" + boundary)
        .Skip(1)
        .TakeWhile(section => !section.StartsWith("--"))
        .Select(section => section[2..^2])
        .Select(ParsePart)
        .ToList();
}

// A part with no header of its own starts with the blank line.
static MimePart ParsePart(string section)
{
    if (section.StartsWith("\r\n"))
    {
        return new MimePart(Header: "", Body: section[2..]);
    }

    int headerEnd = section.IndexOf("\r\n\r\n");
    return new MimePart(Header: section[..headerEnd], Body: section[(headerEnd + 4)..]);
}

static void PrintTopHeaderLines(string topHeader)
{
    IEnumerable<string> wantedLines = topHeader
        .Split("\r\n")
        .Where(line => Regex.IsMatch(line, "^(Content-Type|Mime-Version|Subject|From|To):"));
    foreach (string line in wantedLines)
    {
        Console.WriteLine(line);
    }
}

static void PrintFieldNames(string topHeader)
{
    IEnumerable<string> fieldNames = topHeader
        .Split("\r\n")
        .Where(line => Regex.IsMatch(line, "^[A-Za-z-]+:"))
        .Select(line => line[..line.IndexOf(':')]);
    foreach (string fieldName in fieldNames)
    {
        Console.WriteLine(fieldName);
    }
}

static void PrintPartHeaders(List<MimePart> parts)
{
    for (int index = 0; index < parts.Count; index++)
    {
        Console.WriteLine($"part {index + 1}: {DescribeHeader(parts[index])}");
    }
}

static string DescribeHeader(MimePart part)
{
    if (part.Header == "")
    {
        return "no header";
    }

    return part.Header.Replace("\r\n", " | ");
}

// The agent's check: the part marked as an attachment, decoded from base64, is report.csv byte for byte.
static void CheckAttachmentIsTheFile(List<MimePart> parts, string reportPath)
{
    MimePart attached = parts.Single(part => part.Header.Contains("Content-Disposition: attachment"));
    byte[] decoded = Convert.FromBase64String(attached.Body);
    byte[] report = File.ReadAllBytes(reportPath);
    string fileName = Regex.Match(attached.Header, "filename=\"([^\"]+)\"").Groups[1].Value;
    bool isTheFile = decoded.AsSpan().SequenceEqual(report);
    if (!isTheFile)
    {
        Console.WriteLine($"{fileName} differs from the file");
        return;
    }

    Console.WriteLine($"{fileName}: {decoded.Length} bytes, the same as the file");
}

record MimePart(string Header, string Body);
