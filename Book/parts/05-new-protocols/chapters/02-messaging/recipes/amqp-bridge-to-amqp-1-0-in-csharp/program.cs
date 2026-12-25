// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Bridges AMQP 0-9-1 and AMQP 1.0 with Surl.Api and Curl.Api, in one process: a message put on a queue is
// received over either version, and once over one it is gone for the other.
// Run: dotnet run program.cs -- <scenario>
//   solution   a message on orders, received over 1.0, then looked for over 0-9-1
//   reverse    a message on orders, received over 0-9-1
//   order      two messages, taken one over each version, in the order sent
//   address    a different address holds nothing; the message is still on orders
//   wrong      a wrong password on each listener
//   locked     a server with no AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";
bool shouldAllowPlaintextLogin = scenario != "locked";

// One server, two listeners: AMQP 0-9-1 and AMQP 1.0 share its message bus. AllowPlaintextAuthentication is
// --allow-plaintext-auth, which lets alice log in with no TLS; the "locked" scenario leaves it off.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "amqp://127.0.0.1:0", "amqp1://127.0.0.1:0" },
    AllowPlaintextAuthentication = shouldAllowPlaintextLogin,
};
serverOptions.Accounts.Add(new SurlAccount("alice", "s3cret"));
serverOptions.Queues.Add("orders");
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
await using CurlClient client = CurlClient.Create();

Uri amqp091Url = server.BoundUrls[0];
Uri amqp1Url = server.BoundUrls[1];

switch (scenario)
{
    case "solution":
        await PutOnOrdersAsync("hello");
        Console.WriteLine($"over 1.0: {await ReceiveAsync("1.0", "orders")}");
        Console.WriteLine($"over 0-9-1 after: [{await ReceiveAsync("0-9-1", "orders")}]");
        break;
    case "reverse":
        await PutOnOrdersAsync("back");
        Console.WriteLine($"over 0-9-1: {await ReceiveAsync("0-9-1", "orders")}");
        break;
    case "order":
        await PutOnOrdersAsync("one");
        await PutOnOrdersAsync("two");
        string firstOver1 = await ReceiveAsync("1.0", "orders");
        string secondOver091 = await ReceiveAsync("0-9-1", "orders");
        Console.WriteLine($"over 1.0: {firstOver1}, then over 0-9-1: {secondOver091}");
        break;
    case "address":
        await PutOnOrdersAsync("only-orders");
        await ReceiveFromRefundsForTwoSecondsAsync();
        Console.WriteLine($"orders over 1.0: {await ReceiveAsync("1.0", "orders")}");
        break;
    case "wrong":
        Console.WriteLine($"1.0: {await ReceiveAsync("1.0", "orders", password: "wrong")}");
        Console.WriteLine($"0-9-1: {await ReceiveAsync("0-9-1", "orders", password: "wrong")}");
        break;
    case "locked":
        Console.WriteLine($"1.0: {await ReceiveAsync("1.0", "orders")}");
        Console.WriteLine($"0-9-1: {await ReceiveAsync("0-9-1", "orders")}");
        break;
}

return 0;

// An AMQP 1.0 receive from an address with nothing on it waits, so give it two seconds.
async Task ReceiveFromRefundsForTwoSecondsAsync()
{
    using var twoSecondLimit = new CancellationTokenSource(TimeSpan.FromSeconds(2));
    string received = await ReceiveAsync("1.0", "refunds", twoSecondLimit.Token);
    Console.WriteLine($"refunds over 1.0: {received}");
}

// AMQP 0-9-1 names a virtual host and then the queue; %2F is the virtual host /. AMQP 1.0 has only the address.
string QueueUrl(string version, string queue)
{
    if (version == "0-9-1")
    {
        return $"{amqp091Url}%2F/{queue}";
    }

    return $"{amqp1Url}{queue}";
}

CurlRequest ReceiveRequest(string version, string queue, string password) =>
    new(HttpMethod.Get, QueueUrl(version, queue))
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
    };

// The publisher, from the server's side: Curl.Api does not publish over AMQP, so the message is put on the
// queue directly, as a producer of either version would leave it.
Task PutOnOrdersAsync(string text) => server.Messages.EnqueueAsync("orders", Encoding.UTF8.GetBytes(text));

// A GET takes one message and answers its body; an empty 0-9-1 queue answers nothing.
async Task<string> ReceiveAsync(string version, string queue, CancellationToken cancellationToken = default, string password = "s3cret")
{
    try
    {
        CurlResponse response = await client.SendAsync(ReceiveRequest(version, queue, password), cancellationToken);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync(cancellationToken);
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
    catch (OperationCanceledException)
    {
        return "cancelled";
    }
}
