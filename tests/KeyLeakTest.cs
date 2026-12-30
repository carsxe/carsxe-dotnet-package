// Checks that no exception shows the API key or the request URL, then runs EndpointTest.
// Uses fake keys and never calls the live API.
// Run it with: dotnet run --project tests
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using carsxe;

var failures = 0;

// The second key changes when it is URL-encoded.
foreach (var key in new[] { "fake_key_123", "fake/key+456=", "fake key&%41\"é" })
{
    // The server repeats the URL and the key in its answer.
    using var unauthorized = new HttpClient(new FakeHandler((request, _) => Task.FromResult(
        new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent($"Invalid API key {key} for {request.RequestUri!.AbsoluteUri}")
        })));
    await Check<HttpRequestException>("HTTP 401", key, unauthorized, "https://api.example.test",
        "failed with 401: Unauthorized. Body: Invalid API key [REDACTED] for https://api.example.test/");

    // The server repeats the key in other encodings.
    using var encoded = new HttpClient(new FakeHandler((_, _) => Task.FromResult(
        new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent($"{WebUtility.UrlEncode(key)} {Uri.EscapeDataString(key).ToLowerInvariant()} {JsonSerializer.Serialize(key)}")
        })));
    await Check<HttpRequestException>("HTTP 401 with an encoded key", key, encoded, "https://api.example.test",
        "Body: [REDACTED] [REDACTED] \"[REDACTED]\"");

    // The JSON parser quotes words that start like null, true or false.
    foreach (var body in new[] { key, "n" + key, "{\"a\":t" + key, "<p>" + key })
    {
        using var invalidJson = new HttpClient(new FakeHandler((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) })));
        await Check<JsonException>("invalid JSON", key, invalidJson, "https://api.example.test", "is not valid JSON");
    }

    // A real local server, because HttpClient itself follows redirects.
    var port = FreePort();
    using var server = new HttpListener();
    server.Prefixes.Add($"http://127.0.0.1:{port}/");
    server.Start();
    var target = "";
    var serving = Task.Run(async () =>
    {
        while (true)
        {
            HttpListenerContext context;
            try { context = await server.GetContextAsync(); }
            catch (Exception) when (!server.IsListening) { return; }
            var response = context.Response;
            if (context.Request.Url!.AbsolutePath.StartsWith("/end/"))
            {
                response.StatusCode = 401;
            }
            else
            {
                response.StatusCode = 307;
                response.Headers["Location"] = target;
            }
            var text = System.Text.Encoding.UTF8.GetBytes($"See {target}");
            await response.OutputStream.WriteAsync(text);
            response.Close();
        }
    });
    var escaped = Uri.EscapeDataString(key);
    foreach (var (name, location, expected) in new[]
    {
        ("redirect to a 401", $"/end/{escaped}?key={escaped}", "failed with 401"),
        ("redirect loop", $"/loop/{escaped}?key={escaped}", "failed with 307"),
        ("redirect to a bad URL", $"http://[bad/{escaped}", "failed with 307"),
        ("redirect to a closed port", $"http://127.0.0.1:1/{escaped}?key={escaped}", "127.0.0.1:1"),
    })
    {
        target = location;
        using var redirected = new HttpClient(new SocketsHttpHandler { UseProxy = false });
        await Check<HttpRequestException>(name, key, redirected, $"http://127.0.0.1:{port}", expected);
    }
    server.Stop();
    await serving;

    // A redirect to a host name with the key in it, or a custom handler, can put the key in a network error.
    using var network = new HttpClient(new FakeHandler((request, _) =>
        throw new HttpRequestException($"No host {key}", new Exception(request.RequestUri!.AbsoluteUri))));
    await Check<HttpRequestException>("network error with the key", key, network, "https://api.example.test", "No host [REDACTED]");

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

failures += await EndpointTest.Run();

Console.WriteLine(failures == 0 ? "All checks passed" : $"{failures} checks failed");
return failures == 0 ? 0 : 1;

async Task Check<T>(string name, string key, HttpClient http, string baseUrl, string expected) where T : Exception
{
    var client = new CarsXE(key, http, baseUrl);
    await CheckCall<T>($"GET {name}", key, expected,
        () => client.Specs(new Dictionary<string, string> { ["vin"] = "WBAFR7C57CC811956" }));
    await CheckCall<T>($"GET v1 {name}", key, expected,
        () => client.MarketValueV1(new Dictionary<string, string> { ["vin"] = "WBAFR7C57CC811956" }));
    await CheckCall<T>($"POST {name}", key, expected,
        () => client.RecallsBatchSubmit(new { vins = new[] { "WBAFR7C57CC811956" } }));
    await CheckCall<T>($"DELETE {name}", key, expected,
        () => client.WatchlistUnregister(new { vins = new[] { "WBAFR7C57CC811956" } }));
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
            : text.Contains("source=dotnet") && !text.Contains("Body:") ? "the request URL is in the exception"
            : ex.GetType() != typeof(T) ? $"threw {ex.GetType()}"
            : !ex.Message.Contains(expected) ? $"unexpected message: {ex.Message}"
            : "";
    }
    if (problem != "") failures++;
    Console.WriteLine(problem == "" ? $"ok: {name}" : $"FAIL: {name}: {problem}");
}

static int FreePort()
{
    var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    return port;
}

class FakeHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;
    public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) => _respond = respond;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => _respond(request, token);
}
