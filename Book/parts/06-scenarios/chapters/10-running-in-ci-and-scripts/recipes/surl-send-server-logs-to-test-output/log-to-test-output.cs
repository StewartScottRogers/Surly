// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Each test gets its own in-process server whose log goes to the test's output, line by line,
// so a failing test shows what the server saw. A small runner stands in for the test framework:
// it keeps each test's output and prints it only when the test fails, as MSTest and NUnit do.
// Run: dotnet run log-to-test-output.cs [-- verbose|info]
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;

bool isInfoAsked = args is ["info", ..];
LogLevel logLevel = isInfoAsked ? LogLevel.Info : LogLevel.Verbose;

int failedCount = 0;
failedCount += await RunAsync("fetches the report", output => FetchTestAsync(output, "report.csv"));
failedCount += await RunAsync("fetches the summary", output => FetchTestAsync(output, "summary.csv"));
return failedCount == 0 ? 0 : 1;

// One test: a server with report.csv, its log in this test's output; fetch a path, expect 200.
async Task FetchTestAsync(Action<string> writeTestOutput, string path)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        Log = new TestOutputWriter(writeTestOutput),
        LogLevel = logLevel,
    };
    options.Files["report.csv"] = "id,total\n1,40\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(options);

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}"), CancellationToken.None);
    await response.Body.DisposeAsync();
    if (response.StatusCode != 200)
    {
        throw new Exception($"expected 200 for {path}, got {response.StatusCode}");
    }
}

// The stand-in framework: runs a test with its own output, reports it, and shows the output of a failure.
static async Task<int> RunAsync(string testName, Func<Action<string>, Task> test)
{
    var outputLines = new List<string>();
    void WriteTestOutput(string line)
    {
        lock (outputLines)
        {
            outputLines.Add(line);
        }
    }

    try
    {
        await test(WriteTestOutput);
        Console.WriteLine($"PASS {testName}");
        return 0;
    }
    catch (Exception failure)
    {
        Console.WriteLine($"FAIL {testName}: {failure.Message}");
        foreach (string line in outputLines)
        {
            Console.WriteLine($"  {line}");
        }

        return 1;
    }
}

// A TextWriter that hands each whole line to the test's output, such as MSTest's
// TestContext.WriteLine. The server writes from several threads, so it locks.
sealed class TestOutputWriter(Action<string> writeLine) : TextWriter
{
    private readonly StringBuilder _currentLine = new();

    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value)
    {
        lock (_currentLine)
        {
            if (value == '\n')
            {
                HandOverTheCurrentLine();
                return;
            }

            _currentLine.Append(value);
        }
    }

    public override void Write(string? value)
    {
        lock (_currentLine)
        {
            foreach (char character in value ?? "")
            {
                Write(character);
            }
        }
    }

    public override void WriteLine(string? value)
    {
        lock (_currentLine)
        {
            Write(value);
            Write('\n');
        }
    }

    private void HandOverTheCurrentLine()
    {
        writeLine("[surl] " + _currentLine.ToString().TrimEnd('\r'));
        _currentLine.Clear();
    }
}
