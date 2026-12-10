// Minimal ASP.NET Core SignalR hub for curl fitness reviews.
// Hubs: /hub (anonymous), /authhub (requires "Authorization: Bearer test-token" or ?access_token=test-token).
// Hub methods: Echo(string) -> returns the string; Broadcast(string) -> sends "message" to all clients;
//              Add(int,int) -> int; StreamCount(int n) -> server-to-client stream 0..n-1.
using Microsoft.AspNetCore.SignalR;
using System.Runtime.CompilerServices;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR().AddMessagePackProtocolIfAvailable();
var app = builder.Build();
app.MapGet("/health", () => "ok");
app.MapHub<EchoHub>("/hub");
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/authhub"))
    {
        var auth = ctx.Request.Headers.Authorization.ToString();
        var qs = ctx.Request.Query["access_token"].ToString();
        if (auth != "Bearer test-token" && qs != "test-token") { ctx.Response.StatusCode = 401; return; }
    }
    await next();
});
app.MapHub<EchoHub>("/authhub");
app.Run();

public class EchoHub : Hub
{
    public string Echo(string message) => message;
    public int Add(int a, int b) => a + b;
    public Task Broadcast(string message) => Clients.All.SendAsync("message", message);
    public async IAsyncEnumerable<int> StreamCount(int n, [EnumeratorCancellation] CancellationToken ct)
    {
        for (var i = 0; i < n; i++) { ct.ThrowIfCancellationRequested(); yield return i; await Task.Delay(50, ct); }
    }
}

static class Ext
{
    // JSON protocol only (MessagePack needs an extra package); kept as a no-op hook.
    public static ISignalRServerBuilder AddMessagePackProtocolIfAvailable(this ISignalRServerBuilder b) => b;
}
