// Checks the method, path, query and body of each market value, plate decoder, vehicle, campaign and watchlist request.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using carsxe;

static class EndpointTest
{
    // The key changes when it is URL-encoded.
    private const string Key = "fake/key+4 5&6=";
    private const string Auth = "key=fake%2Fkey%2B4%205%266%3D&source=dotnet";

    private static readonly object Loan = new { vin = "VIN", mileage = 0, zip = "01234", loan_term_months = 48 };
    private const string LoanJson = """{"vin":"VIN","mileage":0,"zip":"01234","loan_term_months":48}""";

    public static async Task<int> Run()
    {
        var failures = 0;

        // Expected method, path, query without key and source, JSON body
        async Task Sends(string method, string path, string query, string? body, Func<CarsXE, Task<JsonDocument>> call)
        {
            var actual = "nothing was sent";
            using var http = new HttpClient(new FakeHandler(async (request, token) =>
            {
                var uri = request.RequestUri!;
                var sent = request.Content == null ? null : await request.Content.ReadAsStringAsync(token);
                actual = $"{request.Method} {uri.GetLeftPart(UriPartial.Path)} {Sorted(uri.Query.TrimStart('?'))} {sent} {request.Content?.Headers.ContentType?.MediaType}";
                return new HttpResponseMessage { Content = new StringContent("""{"ok":true}""") };
            }));
            var fullQuery = Sorted(query == "" ? Auth : $"{query}&{Auth}");
            var expected = $"{method} https://api.carsxe.com{path} {fullQuery} {body} {(body == null ? null : "application/json")}";
            using var result = await call(new CarsXE(Key, http));
            Report($"{method} {path}", actual != expected ? $"\n  expected {expected}\n  sent     {actual}"
                : !result.RootElement.GetProperty("ok").GetBoolean() ? "wrong result" : "");
        }

        async Task Requires(string name, string missing, Func<CarsXE, Task> call)
        {
            var problem = "nothing was thrown";
            using var http = new HttpClient(new FakeHandler((_, _) => throw new InvalidOperationException("a request was sent")));
            try
            {
                await call(new CarsXE(Key, http));
            }
            catch (Exception ex)
            {
                problem = ex is ArgumentException && ex.Message == $"Missing required parameter: {missing}" ? "" : ex.Message;
            }
            Report($"{name} requires {missing}", problem);
        }

        void Report(string name, string problem)
        {
            if (problem != "") failures++;
            Console.WriteLine(problem == "" ? $"ok: {name}" : $"FAIL: {name}: {problem}");
        }

        await Sends("GET", "/v2/marketvalue", "vin=VIN&state=CA", null,
            c => c.MarketValue(Params(("vin", "VIN"), ("state", "CA"))));
        await Sends("GET", "/marketvalue", "vin=VIN", null,
            c => c.MarketValueV1(Params(("vin", "VIN"))));
        // The API can answer with JSON when XML was requested. It ignores the case of format.
        foreach (var format in new[] { "json", "xml", "XML" })
            await Sends("GET", "/marketvalue", $"vin=VIN&format={format}", null,
                c => c.MarketValueV1(Params(("vin", "VIN"), ("format", format))));

        // PlateDecoder adds the default country to the request, not to the caller's dictionary.
        foreach (var (parameters, query) in new[]
        {
            (Params(("plate", "7XER187"), ("state", "CA")), "plate=7XER187&state=CA&country=US"),
            (Params(("plate", "7XER187"), ("state", "CA"), ("country", " ")), "plate=7XER187&state=CA&country=US"),
            (Params(("plate", "7XER187"), ("state", "ON"), ("country", "CA")), "plate=7XER187&state=ON&country=CA"),
            // The copy keeps the caller's comparer, so other letter cases still work.
            (new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Plate"] = "7XER187", ["State"] = "CA" }, "Plate=7XER187&State=CA&country=US"),
        })
        {
            var before = parameters.ToArray();
            await Sends("GET", "/v2/platedecoder", query, null, c => c.PlateDecoder(parameters));
            Report("PlateDecoder does not change the caller's dictionary",
                parameters.SequenceEqual(before) ? "" : $"it is now {string.Join(", ", parameters)}");
        }

        await Sends("GET", "/v1/recalls-campaigns", "make=land%20rover&code=37M2", null,
            c => c.RecallsCampaigns(Params(("make", "land rover"), ("code", "37M2"))));
        await Sends("POST", "/v1/recalls-campaigns/bulk", "", """{"make":"volkswagen","codes":["37M2","24TT"]}""",
            c => c.RecallsCampaignsBulk(new { make = "volkswagen", codes = new[] { "37M2", "24TT" } }));
        await Sends("GET", "/v1/vehicle/dimensions", "vin=VIN", null,
            c => c.VehicleDimensions(Params(("vin", "VIN"))));
        await Sends("GET", "/v1/vehicle/dimensions", "plate=7XER187&state=CA", null,
            c => c.VehicleDimensions(Params(("plate", "7XER187"), ("state", "CA"))));
        await Sends("GET", "/v1/vehicle/dimensions", "year=2023&make=Toyota&model=Camry&trim=LE", null,
            c => c.VehicleDimensions(Params(("year", "2023"), ("make", "Toyota"), ("model", "Camry"), ("trim", "LE"))));
        await Sends("POST", "/v1/vehicle/classify", "", """{"upload_url":"https://example.com/plate.jpg"}""",
            c => c.VehicleClassify("https://example.com/plate.jpg"));
        await Sends("GET", "/v1/vehicle/tco", "vin=VIN&zip=01234&annual_miles=0", null,
            c => c.VehicleTco(Params(("vin", "VIN"), ("zip", "01234"), ("annual_miles", "0"))));
        await Sends("GET", "/v1/vehicle/tco", "vin=VIN&zip=01234&annual_miles=12000&years=3", null,
            c => c.VehicleTco(Params(("vin", "VIN"), ("zip", "01234"), ("annual_miles", "12000"), ("years", "3"))));
        await Sends("POST", "/v1/vehicle/collateral-score", "", LoanJson, c => c.CollateralScore(Loan));
        await Sends("POST", "/v1/vehicle/collateral-score/batch", "", $$"""{"vehicles":[{{LoanJson}}],"webhook_url":"https://example.com/hook"}""",
            c => c.CollateralScoreBatchSubmit(new { vehicles = new[] { Loan }, webhook_url = "https://example.com/hook" }));
        await Sends("GET", "/v1/vehicle/collateral-score/batch", "batch_id=b1", null,
            c => c.CollateralScoreBatchStatus(Params(("batch_id", "b1"))));
        await Sends("GET", "/v1/watchlist", "", null, c => c.Watchlist());
        await Sends("GET", "/v1/watchlist", "limit=25&cursor=c1", null,
            c => c.Watchlist(Params(("limit", "25"), ("cursor", "c1"))));
        await Sends("POST", "/v1/watchlist/register", "",
            """{"vins":["VIN"],"events":["recall_new","value_shift"],"webhook_url":"https://example.com/hook","metadata":{"fleet_id":"f1"},"value_alert":{"interval_days":7,"threshold_percent":8}}""",
            c => c.WatchlistRegister(new
            {
                vins = new[] { "VIN" },
                events = new[] { "recall_new", "value_shift" },
                webhook_url = "https://example.com/hook",
                metadata = new { fleet_id = "f1" },
                value_alert = new { interval_days = 7, threshold_percent = 8 }
            }));
        await Sends("DELETE", "/v1/watchlist/unregister", "", """{"vins":["VIN"]}""",
            c => c.WatchlistUnregister(new { vins = new[] { "VIN" } }));
        await Sends("GET", "/v1/watchlist/dashboard", "", null, c => c.WatchlistDashboard());
        await Sends("POST", "/v1/watchlist/test", "", """{"vin":"VIN"}""", c => c.WatchlistTest(new { vin = "VIN" }));
        await Sends("GET", "/v1/watchlist/events", "", null, c => c.WatchlistEvents());
        await Sends("GET", "/v1/watchlist/events", "limit=25&cursor=c1", null,
            c => c.WatchlistEvents(Params(("limit", "25"), ("cursor", "c1"))));

        // A dictionary works as a body too. Null fields are left out.
        await Sends("POST", "/v1/vehicle/collateral-score", "", """{"vin":"VIN","mileage":1,"zip":"01234"}""",
            c => c.CollateralScore(new Dictionary<string, object?> { ["vin"] = "VIN", ["mileage"] = 1, ["zip"] = "01234", ["loan_term_months"] = null }));

        // Leave out each required field in turn.
        var get = new (string Name, Func<CarsXE, IDictionary<string, string>, Task> Call, string[] Required)[]
        {
            ("MarketValueV1", (c, p) => c.MarketValueV1(p), new[] { "vin" }),
            ("RecallsCampaigns", (c, p) => c.RecallsCampaigns(p), new[] { "make", "code" }),
            ("VehicleTco", (c, p) => c.VehicleTco(p), new[] { "vin", "zip", "annual_miles" }),
            ("CollateralScoreBatchStatus", (c, p) => c.CollateralScoreBatchStatus(p), new[] { "batch_id" }),
        };
        foreach (var (name, call, required) in get)
            foreach (var missing in required)
                await Requires(name, missing, c => call(c, required.Where(r => r != missing).ToDictionary(r => r, _ => "x")));

        var send = new (string Name, Func<CarsXE, object, Task> Call, string[] Required)[]
        {
            ("RecallsCampaignsBulk", (c, b) => c.RecallsCampaignsBulk(b), new[] { "make", "codes" }),
            ("CollateralScore", (c, b) => c.CollateralScore(b), new[] { "vin", "mileage", "zip" }),
            ("CollateralScoreBatchSubmit", (c, b) => c.CollateralScoreBatchSubmit(b), new[] { "vehicles" }),
            ("WatchlistRegister", (c, b) => c.WatchlistRegister(b), new[] { "vins", "events", "webhook_url" }),
            ("WatchlistUnregister", (c, b) => c.WatchlistUnregister(b), new[] { "vins" }),
            ("WatchlistTest", (c, b) => c.WatchlistTest(b), new[] { "vin" }),
        };
        foreach (var (name, call, required) in send)
            foreach (var missing in required)
                await Requires(name, missing, c => call(c, required.ToDictionary(r => r, r => r == missing ? null : "x")));

        await Requires("VehicleClassify", "imageUrl", c => c.VehicleClassify(" "));

        return failures;
    }

    private static Dictionary<string, string> Params(params (string Name, string Value)[] items) =>
        items.ToDictionary(item => item.Name, item => item.Value);

    // The order of query parameters does not matter.
    private static string Sorted(string query) => string.Join("&", query.Split('&').OrderBy(part => part, StringComparer.Ordinal));
}
