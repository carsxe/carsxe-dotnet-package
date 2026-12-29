// Checks that no exception shows the API key. Uses fake keys and never calls the live API.
// Run it with: dotnet run --project tests
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using carsxe;

var failures = 0;

// The second key changes when it is URL-encoded.
foreach (var key in new[] { "fake_key_123", "fake/key+456=" })
{
    // The server repeats the URL and the key in its answer.
    using var unauthorized = new HttpClient(new FakeHandler((request, _) => Task.FromResult(
        new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent($"Invalid API key {key} for {request.RequestUri!.AbsoluteUri}")
        })));
    await Check<HttpRequestException>("HTTP 401", key, unauthorized, "https://api.example.test",
        "failed with 401: Unauthorized. Body: Invalid API key [REDACTED] for https://api.example.test/");

    // Nothing listens on this local port.
    using var refused = new HttpClient(new SocketsHttpHandler { UseProxy = false });
    await Check<HttpRequestException>("refused connection", key, refused, "http://127.0.0.1:1", "127.0.0.1:1");

    using var timeout = new HttpClient(new FakeHandler(async (_, token) =>
    {
        await Task.Delay(Timeout.Infinite, token);
        return new HttpResponseMessage();
    })) { Timeout = TimeSpan.FromMilliseconds(200) };
    await Check<TaskCanceledException>("timeout", key, timeout, "https://api.example.test", "Timeout");
}

Console.WriteLine(failures == 0 ? "All key leak checks passed" : $"{failures} key leak checks failed");
return failures == 0 ? 0 : 1;

async Task Check<T>(string name, string key, HttpClient http, string baseUrl, string expected) where T : Exception
{
    var client = new CarsXE(key, http, baseUrl);
    await CheckCall<T>($"GET {name}", key, expected,
        () => client.Specs(new Dictionary<string, string> { ["vin"] = "WBAFR7C57CC811956" }));
    await CheckCall<T>($"POST {name}", key, expected,
        () => client.RecallsBatchSubmit(new { vins = new[] { "WBAFR7C57CC811956" } }));
}

async Task CheckCall<T>(string name, string key, string expected, Func<Task> send) where T : Exception
{
    var problem = "nothing was thrown";
    try
    {
        await send();
    }
    catch (Exception ex)
    {
        // ToString() includes the message and all inner exceptions.
        var text = ex.ToString();
        problem = text.Contains(key) || text.Contains(Uri.EscapeDataString(key)) ? "the key is in the exception"
            : ex.GetType() != typeof(T) ? $"threw {ex.GetType()}"
            : !ex.Message.Contains(expected) ? $"unexpected message: {ex.Message}"
            : "";
    }
    if (problem != "") failures++;
    Console.WriteLine(problem == "" ? $"ok: {name}" : $"FAIL: {name}: {problem}");
}

class FakeHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;
    public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) => _respond = respond;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => _respond(request, token);
}
