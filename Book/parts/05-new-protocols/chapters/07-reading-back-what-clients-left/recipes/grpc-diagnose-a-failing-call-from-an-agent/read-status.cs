// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent diagnoses a failing gRPC call from the server's record: surl-mcp runs the gRPC server,
// curl-mcp's curl tool makes the test's call, and the agent reads the exchange from get_exchanges,
// takes the HTTP/2 frames apart, decodes their HPACK-compressed headers and reports, call by call,
// the path the client asked for and the grpc-status and grpc-message the server sent.
// Run: dotnet run read-status.cs -- <case>
//   notfound  the call is answered status 5 with a message (the default)
//   percent   the message holds a percent sign
//   ok        the call succeeds
//   nologin   the server has no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "notfound";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// gRPC on a free port; surl.test.Echo answers with the status the request asks for.
string[] serverArguments = scenario == "nologin" ? [] : ["--allow-anonymous"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "grpc://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string grpcUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await MakeTheTestsCallAsync();

// The agent's part: wait for the exchange to end, then read it back.
JsonElement exchange = await ReadTheExchangeAsync();
const int Http2PrefaceLength = 24;
byte[] clientBytes = JoinChunks(exchange, "received")[Http2PrefaceLength..];
byte[] serverBytes = JoinChunks(exchange, "sent");
Dictionary<int, List<HeaderField>> requestHeadersByStream = Http2HeaderReader.ReadHeadersByStream(clientBytes);
Dictionary<int, List<HeaderField>> responseHeadersByStream = Http2HeaderReader.ReadHeadersByStream(serverBytes);

bool hasAnyCallFailed = false;
foreach ((int streamId, List<HeaderField> responseHeaders) in responseHeadersByStream.OrderBy(entry => entry.Key))
{
    string path = requestHeadersByStream[streamId].First(header => header.Name == ":path").Value;
    string status = LastValueOf(responseHeaders, "grpc-status") ?? "(none)";
    string? message = LastValueOf(responseHeaders, "grpc-message");
    Console.WriteLine($"agent: {DescribeCall(path, status, message)}");
    if (status != "0")
    {
        hasAnyCallFailed = true;
    }
}

return hasAnyCallFailed ? 1 : 0;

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

async Task MakeTheTestsCallAsync()
{
    string request = scenario switch
    {
        "notfound" => """{"message":"order 1042","statusCode":5,"statusMessage":"no such order"}""",
        "percent" => """{"message":"order 1042","statusCode":8,"statusMessage":"disk 100% full"}""",
        _ => """{"message":"order 1042"}""",
    };
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-d", request, grpcUrl + "surl.test.Echo/Echo" },
    });
    JsonElement curlRun = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = curlRun.GetProperty("exitCode").GetInt32();
    string error = curlRun.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string errorShown = error == "" ? "" : $", {error}";
    Console.WriteLine($"test: curl exit {exitCode}{errorShown}");
}

async Task<JsonElement> ReadTheExchangeAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10_000,
    });
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "grpc",
    });
    return exchanges.StructuredContent!.Value.GetProperty("exchanges")[0];
}

// Each direction's bytes, joined: the client's start with the 24-byte HTTP/2 preface.
static byte[] JoinChunks(JsonElement exchange, string direction) =>
    exchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .SelectMany(DecodeChunk)
        .ToArray();

static byte[] DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    if (isBase64)
    {
        return Convert.FromBase64String(data);
    }

    return Encoding.UTF8.GetBytes(data);
}

static string? LastValueOf(List<HeaderField> headers, string name) =>
    headers.LastOrDefault(header => header.Name == name)?.Value;

static string DescribeCall(string path, string status, string? message)
{
    string report = $"{path}: grpc-status {status}{DescribeStatusName(status)}";
    if (message is null)
    {
        return report;
    }

    // grpc-message is percent-encoded on the wire.
    report += $", grpc-message \"{Uri.UnescapeDataString(message)}\"";
    if (message.Contains('%'))
    {
        report += $" (sent as \"{message}\")";
    }

    return report;
}

static string DescribeStatusName(string status)
{
    string[] statusNames =
    [
        "OK", "CANCELLED", "UNKNOWN", "INVALID_ARGUMENT", "DEADLINE_EXCEEDED", "NOT_FOUND",
        "ALREADY_EXISTS", "PERMISSION_DENIED", "RESOURCE_EXHAUSTED", "FAILED_PRECONDITION", "ABORTED",
        "OUT_OF_RANGE", "UNIMPLEMENTED", "INTERNAL", "UNAVAILABLE", "DATA_LOSS", "UNAUTHENTICATED",
    ];
    bool isKnownCode = int.TryParse(status, out int code) && code < statusNames.Length;
    if (!isKnownCode)
    {
        return "";
    }

    return $" ({statusNames[code]})";
}

record HeaderField(string Name, string Value);

// HTTP/2 frames: 3 bytes of length, a type, flags and 4 bytes of stream; HEADERS (1) and CONTINUATION (9)
// carry a header block, which is decoded in order with one HPACK table per direction (RFC 7541).
static class Http2HeaderReader
{
    const int FrameHeaderLength = 9;
    const int HeadersFrame = 1;
    const int ContinuationFrame = 9;
    const int EndHeadersFlag = 0x04;
    const int PaddedFlag = 0x08;
    const int PriorityFlag = 0x20;

    public static Dictionary<int, List<HeaderField>> ReadHeadersByStream(byte[] connectionBytes)
    {
        var headersByStream = new Dictionary<int, List<HeaderField>>();
        var decoder = new HpackDecoder();
        var headerBlock = new List<byte>();
        int position = 0;
        while (position + FrameHeaderLength <= connectionBytes.Length)
        {
            int length = connectionBytes[position] << 16 | connectionBytes[position + 1] << 8 | connectionBytes[position + 2];
            int type = connectionBytes[position + 3];
            int flags = connectionBytes[position + 4];
            int streamId = (connectionBytes[position + 5] & 0x7F) << 24
                | connectionBytes[position + 6] << 16
                | connectionBytes[position + 7] << 8
                | connectionBytes[position + 8];
            int payloadStart = position + FrameHeaderLength;
            byte[] payload = connectionBytes[payloadStart..(payloadStart + length)];
            position = payloadStart + length;

            bool carriesHeaderBlock = type is HeadersFrame or ContinuationFrame;
            if (!carriesHeaderBlock)
            {
                continue;
            }

            headerBlock.AddRange(HeaderBlockFragment(type, flags, payload));
            bool endsHeaderBlock = (flags & EndHeadersFlag) != 0;
            if (!endsHeaderBlock)
            {
                continue;
            }

            if (!headersByStream.TryGetValue(streamId, out List<HeaderField>? streamHeaders))
            {
                streamHeaders = [];
                headersByStream[streamId] = streamHeaders;
            }

            streamHeaders.AddRange(decoder.Decode(headerBlock.ToArray()));
            headerBlock.Clear();
        }

        return headersByStream;
    }

    // A HEADERS frame may start with a pad length and a priority, and end with padding; a CONTINUATION is all block.
    static byte[] HeaderBlockFragment(int type, int flags, byte[] payload)
    {
        if (type == ContinuationFrame)
        {
            return payload;
        }

        bool isPadded = (flags & PaddedFlag) != 0;
        bool hasPriority = (flags & PriorityFlag) != 0;
        int start = (isPadded ? 1 : 0) + (hasPriority ? 5 : 0);
        int paddingLength = isPadded ? payload[0] : 0;
        return payload[start..(payload.Length - paddingLength)];
    }
}

// One HPACK decoder per direction: indexed fields, literals with or without indexing, and table size updates.
class HpackDecoder
{
    const int StaticTableSize = 61;

    // The static table's names (RFC 7541, appendix A); a field read from it here has an empty value.
    static readonly string[] StaticTableNames =
    [
        ":authority", ":method", ":method", ":path", ":path", ":scheme", ":scheme",
        ":status", ":status", ":status", ":status", ":status", ":status", ":status",
        "accept-charset", "accept-encoding", "accept-language", "accept-ranges", "accept",
        "access-control-allow-origin", "age", "allow", "authorization", "cache-control",
        "content-disposition", "content-encoding", "content-language", "content-length",
        "content-location", "content-range", "content-type", "cookie", "date", "etag", "expect",
        "expires", "from", "host", "if-match", "if-modified-since", "if-none-match", "if-range",
        "if-unmodified-since", "last-modified", "link", "location", "max-forwards",
        "proxy-authenticate", "proxy-authorization", "range", "referer", "refresh", "retry-after",
        "server", "set-cookie", "strict-transport-security", "transfer-encoding", "user-agent",
        "vary", "via", "www-authenticate",
    ];

    readonly List<HeaderField> dynamicTable = [];
    byte[] block = [];
    int position;

    public List<HeaderField> Decode(byte[] headerBlock)
    {
        block = headerBlock;
        position = 0;
        var fields = new List<HeaderField>();
        while (position < block.Length)
        {
            byte first = block[position];
            bool isIndexedField = (first & 0x80) != 0;
            bool isTableSizeUpdate = (first & 0xE0) == 0x20;
            if (isIndexedField)
            {
                fields.Add(EntryAt(ReadInteger(7)));
                continue;
            }

            if (isTableSizeUpdate)
            {
                ReadInteger(5);
                continue;
            }

            fields.Add(ReadLiteralField(first));
        }

        return fields;
    }

    HeaderField ReadLiteralField(byte first)
    {
        bool isIncrementallyIndexed = (first & 0xC0) == 0x40;
        int nameIndex = ReadInteger(isIncrementallyIndexed ? 6 : 4);
        string name = nameIndex == 0 ? ReadString() : EntryAt(nameIndex).Name;
        var field = new HeaderField(name, ReadString());
        if (isIncrementallyIndexed)
        {
            dynamicTable.Insert(0, field);
        }

        return field;
    }

    HeaderField EntryAt(int index)
    {
        if (index <= StaticTableSize)
        {
            return new HeaderField(StaticTableNames[index - 1], "");
        }

        return dynamicTable[index - StaticTableSize - 1];
    }

    // An integer fills the low bits of its first byte; if they are all ones, 7 more bits follow per byte.
    int ReadInteger(int prefixBits)
    {
        int prefixMaximum = (1 << prefixBits) - 1;
        int value = block[position++] & prefixMaximum;
        if (value < prefixMaximum)
        {
            return value;
        }

        int shift = 0;
        byte next;
        do
        {
            next = block[position++];
            value += (next & 0x7F) << shift;
            shift += 7;
        }
        while ((next & 0x80) != 0);

        return value;
    }

    string ReadString()
    {
        bool isHuffmanCoded = (block[position] & 0x80) != 0;
        int length = ReadInteger(7);
        byte[] raw = block[position..(position + length)];
        position += length;
        if (isHuffmanCoded)
        {
            return HpackHuffman.Decode(raw);
        }

        return Encoding.ASCII.GetString(raw);
    }
}

// HPACK's Huffman code is canonical, so the code lengths alone rebuild it: one letter per symbol 0 to
// 256, A for 5 bits, B for 6 and so on (RFC 7541, appendix B).
static class HpackHuffman
{
    const string CodeLengths = "ISXXXXXXXTZXXZXXXXXXXXZXXXXXXXXXBFFHIBDGFFDGDBBBAAABBBBBBBCDKBHFIBCCCCCCCCCCCCCCCCCCCCCCDCDIOIJBKABABABBBACCBBBABCBAABCCCCCKGJIXPRPPRRRSRSSSSSTSTTRSTSSSSQRSRSSTRQPRRSSQSRRTQRSSQQRQSRSSPRRRSRRSVVPORSRUVVVWWVTUOQVWWVWTQQVVXWWWPTPQRQQSRRUUTTVSVWVVWWWWWXWWWWWVZ";
    const int ShortestCodeLength = 5;

    static readonly Dictionary<(int Length, int Code), int> SymbolsByCode = BuildCanonicalCode();

    public static string Decode(byte[] raw)
    {
        var text = new StringBuilder();
        int bitCount = 0;
        int code = 0;
        foreach (byte octet in raw)
        {
            for (int bit = 7; bit >= 0; bit--)
            {
                code = code << 1 | (octet >> bit & 1);
                bitCount++;
                if (SymbolsByCode.TryGetValue((bitCount, code), out int symbol))
                {
                    text.Append((char)symbol);
                    bitCount = 0;
                    code = 0;
                }
            }
        }

        return text.ToString();
    }

    // Canonical order: shorter codes first, then by symbol; each code is the last one plus one, shifted left
    // by however many bits longer it is.
    static Dictionary<(int Length, int Code), int> BuildCanonicalCode()
    {
        IEnumerable<int> symbolsInCodeOrder = Enumerable.Range(0, 257)
            .OrderBy(symbol => CodeLengths[symbol])
            .ThenBy(symbol => symbol);
        var symbolsByCode = new Dictionary<(int Length, int Code), int>();
        int code = -1;
        int previousLength = ShortestCodeLength;
        foreach (int symbol in symbolsInCodeOrder)
        {
            int length = CodeLengths[symbol] - 'A' + ShortestCodeLength;
            code = (code + 1) << (length - previousLength);
            previousLength = length;
            symbolsByCode[(length, code)] = symbol;
        }

        return symbolsByCode;
    }
}
