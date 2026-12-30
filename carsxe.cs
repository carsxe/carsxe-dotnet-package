using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace carsxe
{
    /// <summary>
    /// CarsXE API client for .NET (method parameter shapes match the Swift example:
    /// GET endpoints take IDictionary&lt;string,string&gt; and POST endpoints take a single imageUrl string)
    /// </summary>
    public class CarsXE : IAsyncDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _baseUrl;
        private readonly bool _disposeHttpClient;

        /// <summary>
        /// Create a new CarsXE client.
        /// </summary>
        /// <param name="apiKey">Your CarsXE API key.</param>
        /// <param name="httpClient">Optional HttpClient instance to use. If null, a new HttpClient will be created and disposed by the client.</param>
        /// <param name="apiBaseUrl">Optional base URL for the API (defaults to https://api.carsxe.com).</param>
        public CarsXE(string apiKey, HttpClient? httpClient = null, string? apiBaseUrl = null)
        {
            _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
            _baseUrl = apiBaseUrl?.TrimEnd('/') ?? "https://api.carsxe.com";
            if (httpClient is null)
            {
                _httpClient = new HttpClient();
                _disposeHttpClient = true;
            }
            else
            {
                _httpClient = httpClient;
                _disposeHttpClient = false;
            }
        }

        public string GetApiKey() => _apiKey;
        public string GetBaseUrl() => _baseUrl;

        private static string BuildQueryString(IDictionary<string, string> parameters)
        {
            var parts = parameters
                .Where(kv => kv.Value != null)
                .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}");
            return string.Join("&", parts);
        }

        private string BuildUrl(string endpoint, IDictionary<string, string>? queryParams = null)
        {
            var dict = new Dictionary<string, string>(queryParams ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase)
            {
                ["key"] = _apiKey,
                ["source"] = "dotnet"
            };
            return $"{_baseUrl.TrimEnd('/')}/{endpoint}?{BuildQueryString(dict)}";
        }

        private async Task<JsonDocument> GetAsync(string endpoint, IDictionary<string, string> queryParams)
        {
            var content = await GetRawAsync(endpoint, queryParams).ConfigureAwait(false);
            return ParseJson(endpoint, content);
        }

        private async Task<string> GetRawAsync(string endpoint, IDictionary<string, string> queryParams)
        {
            return await SendAsync(HttpMethod.Get, endpoint, BuildUrl(endpoint, queryParams)).ConfigureAwait(false);
        }

        private Task<JsonDocument> PostJsonAsync(string endpoint, object body) => SendJsonAsync(HttpMethod.Post, endpoint, body);

        private Task<JsonDocument> DeleteJsonAsync(string endpoint, object body) => SendJsonAsync(HttpMethod.Delete, endpoint, body);

        private async Task<JsonDocument> SendJsonAsync(HttpMethod method, string endpoint, object body)
        {
            using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            var response = await SendAsync(method, endpoint, BuildUrl(endpoint), content).ConfigureAwait(false);
            return ParseJson(endpoint, response);
        }

        // Errors name the endpoint only. The full URL holds the API key.
        private async Task<string> SendAsync(HttpMethod method, string endpoint, string url, HttpContent? body = null)
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = body,
                Version = _httpClient.DefaultRequestVersion,
                VersionPolicy = _httpClient.DefaultVersionPolicy
            };
            try
            {
                using var res = await _httpClient.SendAsync(request).ConfigureAwait(false);
                var content = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(HideKey($"{method} request to {endpoint} failed with {(int)res.StatusCode}: {res.ReasonPhrase}. Body: {content}"));
                }
                return content;
            }
            // For example, a redirect to a host name that has the key in it. The inner exception can repeat the key.
            catch (HttpRequestException ex) when (HideKey(ex.ToString()) != ex.ToString())
            {
                throw new HttpRequestException(HideKey(ex.Message), null, ex.StatusCode);
            }
        }

        private static JsonDocument ParseJson(string endpoint, string content)
        {
            JsonException error;
            try
            {
                return JsonDocument.Parse(content);
            }
            catch (JsonException ex)
            {
                error = ex;
            }
            // The original message can quote the response, which can repeat the API key.
            throw new JsonException($"The response from {endpoint} is not valid JSON.", error.Path, error.LineNumber, error.BytePositionInLine);
        }

        // The response body can repeat the API key, as it is or encoded.
        private string HideKey(string text)
        {
            if (_apiKey.Length == 0) return text;
            var forms = new[]
            {
                _apiKey,
                Uri.EscapeDataString(_apiKey),
                WebUtility.UrlEncode(_apiKey),
                JsonEncodedText.Encode(_apiKey).ToString()
            };
            return forms.Aggregate(text, (result, form) => result.Replace(form, "[REDACTED]", StringComparison.OrdinalIgnoreCase));
        }

        private static void Require(params (bool condition, string name)[] checks)
        {
            foreach (var (condition, name) in checks)
            {
                if (!condition)
                    throw new ArgumentException($"Missing required parameter: {name}");
            }
        }

        private static void RequireParams(IDictionary<string, string> parameters, params string[] names)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            foreach (var name in names)
            {
                Require((parameters.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value), name));
            }
        }

        // Checks the required fields of a JSON body and leaves out null fields.
        private static Dictionary<string, JsonElement> BuildBody(object body, params string[] required)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            var element = JsonSerializer.SerializeToElement(body);
            if (element.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("The body must be an object with named fields", nameof(body));

            var fields = new Dictionary<string, JsonElement>();
            foreach (var field in element.EnumerateObject())
            {
                if (field.Value.ValueKind != JsonValueKind.Null) fields[field.Name] = field.Value;
            }
            foreach (var name in required)
            {
                Require((fields.TryGetValue(name, out var value)
                    && !(value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(value.GetString())), name));
            }
            return fields;
        }

        // --- Public API (signatures match the Swift example parameter shapes) ---

        // specs: GET /specs
        // Required: vin
        public async Task<JsonDocument> Specs(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("vin") && !string.IsNullOrWhiteSpace(parameters["vin"]), "vin"));
            return await GetAsync("specs", parameters).ConfigureAwait(false);
        }

        // marketValue: GET /v2/marketvalue
        // Required: vin
        // Optional: state (US state code), mileage (numeric string), condition (excellent|clean|average|rough)
        public async Task<JsonDocument> MarketValue(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("vin") && !string.IsNullOrWhiteSpace(parameters["vin"]), "vin"));
            return await GetAsync("v2/marketvalue", parameters).ConfigureAwait(false);
        }

        // marketValueV1: GET /marketvalue. Legacy v1 endpoint, use MarketValue (v2) for new code.
        // Required: vin
        // Optional: format (keep the default, json, because this method parses JSON)
        public async Task<JsonDocument> MarketValueV1(IDictionary<string, string> parameters)
        {
            RequireParams(parameters, "vin");
            return await GetAsync("marketvalue", parameters).ConfigureAwait(false);
        }

        // history: GET /history
        // Required: vin
        public async Task<JsonDocument> History(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("vin") && !string.IsNullOrWhiteSpace(parameters["vin"]), "vin"));
            return await GetAsync("history", parameters).ConfigureAwait(false);
        }

        // recalls: GET /v1/recalls
        // Required: vin
        public async Task<JsonDocument> Recalls(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("vin") && !string.IsNullOrWhiteSpace(parameters["vin"]), "vin"));
            return await GetAsync("v1/recalls", parameters).ConfigureAwait(false);
        }

        // internationalVinDecoder: GET /v1/international-vin-decoder
        // Required: vin
        public async Task<JsonDocument> InternationalVinDecoder(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("vin") && !string.IsNullOrWhiteSpace(parameters["vin"]), "vin"));
            return await GetAsync("v1/international-vin-decoder", parameters).ConfigureAwait(false);
        }

        // platedecoder: GET /v2/platedecoder
        // Required: plate, country (state/district optional)
        public async Task<JsonDocument> PlateDecoder(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("plate") && !string.IsNullOrWhiteSpace(parameters["plate"]), "plate"));
            // default country to US if not supplied
            if (!parameters.ContainsKey("country") || string.IsNullOrWhiteSpace(parameters["country"]))
            {
                // Copy first, so the caller's dictionary does not change. Keep its comparer for the lookups below.
                parameters = new Dictionary<string, string>(parameters, (parameters as Dictionary<string, string>)?.Comparer)
                {
                    ["country"] = "US"
                };
            }

            var country = parameters["country"]?.Trim().ToLowerInvariant() ?? "us";
            if (country == "pk" || country == "pakistan")
            {
                Require((parameters.ContainsKey("state") && !string.IsNullOrWhiteSpace(parameters["state"]), "state"),
                        (parameters.ContainsKey("district") && !string.IsNullOrWhiteSpace(parameters["district"]), "district"));
            }
            else
            {
                Require((parameters.ContainsKey("state") && !string.IsNullOrWhiteSpace(parameters["state"]), "state"));
            }

            return await GetAsync("v2/platedecoder", parameters).ConfigureAwait(false);
        }

        // images: GET /images
        // Required: make, model
        public async Task<JsonDocument> Images(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("make") && !string.IsNullOrWhiteSpace(parameters["make"]), "make"),
                    (parameters.ContainsKey("model") && !string.IsNullOrWhiteSpace(parameters["model"]), "model"));
            return await GetAsync("images", parameters).ConfigureAwait(false);
        }

        // obdcodesdecoder: GET /obdcodesdecoder
        // Required: code
        public async Task<JsonDocument> ObdCodesDecoder(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("code") && !string.IsNullOrWhiteSpace(parameters["code"]), "code"));
            return await GetAsync("obdcodesdecoder", parameters).ConfigureAwait(false);
        }

        // plateImageRecognition: POST /platerecognition
        // Required: imageUrl (string)
        public async Task<JsonDocument> PlateImageRecognition(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                throw new ArgumentException("Missing required parameter: imageUrl");

            var body = new { image = imageUrl };
            return await PostJsonAsync("platerecognition", body).ConfigureAwait(false);
        }

        // vinOcr: POST /v1/vinocr
        // Required: imageUrl (string)
        public async Task<JsonDocument> VinOcr(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                throw new ArgumentException("Missing required parameter: imageUrl");

            var body = new { image = imageUrl };
            return await PostJsonAsync("v1/vinocr", body).ConfigureAwait(false);
        }

        // yearMakeModel: GET /v1/ymm
        // Required: year, make, model
        public async Task<JsonDocument> YearMakeModel(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("year") && !string.IsNullOrWhiteSpace(parameters["year"]), "year"),
                    (parameters.ContainsKey("make") && !string.IsNullOrWhiteSpace(parameters["make"]), "make"),
                    (parameters.ContainsKey("model") && !string.IsNullOrWhiteSpace(parameters["model"]), "model"));
            return await GetAsync("v1/ymm", parameters).ConfigureAwait(false);
        }

        // lien & theft check: GET /v1/lien-theft
        // Required: vin
        public async Task<JsonDocument> LienAndTheft(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("vin") && !string.IsNullOrWhiteSpace(parameters["vin"]), "vin"));
            return await GetAsync("v1/lien-theft", parameters).ConfigureAwait(false);
        }

        // recallsYmm: GET /v1/recalls-ymm
        // Required: year, make, model
        public async Task<JsonDocument> RecallsYmm(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("year") && !string.IsNullOrWhiteSpace(parameters["year"]), "year"),
                    (parameters.ContainsKey("make") && !string.IsNullOrWhiteSpace(parameters["make"]), "make"),
                    (parameters.ContainsKey("model") && !string.IsNullOrWhiteSpace(parameters["model"]), "model"));
            return await GetAsync("v1/recalls-ymm", parameters).ConfigureAwait(false);
        }

        // recallsBatchSubmit: POST /v1/recalls-batch/submit
        // Required: at least one of vins, csv, csvUrl
        // Optional: webhookUrl
        public async Task<JsonDocument> RecallsBatchSubmit(object body)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            return await PostJsonAsync("v1/recalls-batch/submit", body).ConfigureAwait(false);
        }

        // recallsBatchStatus: GET /v1/recalls-batch/status
        // Required: batchId
        public async Task<JsonDocument> RecallsBatchStatus(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("batchId") && !string.IsNullOrWhiteSpace(parameters["batchId"]), "batchId"));
            return await GetAsync("v1/recalls-batch/status", parameters).ConfigureAwait(false);
        }

        // recallsBatchResults: GET /v1/recalls-batch/results
        // Required: batchId
        public async Task<JsonDocument> RecallsBatchResults(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("batchId") && !string.IsNullOrWhiteSpace(parameters["batchId"]), "batchId"));
            return await GetAsync("v1/recalls-batch/results", parameters).ConfigureAwait(false);
        }

        // recallsBatchDownload: GET /v1/recalls-batch/download
        // Required: batchId
        // Returns CSV text (not JSON)
        public async Task<string> RecallsBatchDownload(IDictionary<string, string> parameters)
        {
            if (parameters == null) throw new ArgumentNullException(nameof(parameters));
            Require((parameters.ContainsKey("batchId") && !string.IsNullOrWhiteSpace(parameters["batchId"]), "batchId"));
            return await GetRawAsync("v1/recalls-batch/download", parameters).ConfigureAwait(false);
        }

        // ymmOptions: GET /v1/ymm-options
        // Optional: dimension, year, make, model, trim
        public async Task<JsonDocument> YmmOptions(IDictionary<string, string>? parameters = null)
        {
            return await GetAsync("v1/ymm-options", parameters ?? new Dictionary<string, string>()).ConfigureAwait(false);
        }

        // recallsCampaigns: GET /v1/recalls-campaigns
        // Required: make, code
        public async Task<JsonDocument> RecallsCampaigns(IDictionary<string, string> parameters)
        {
            RequireParams(parameters, "make", "code");
            return await GetAsync("v1/recalls-campaigns", parameters).ConfigureAwait(false);
        }

        // recallsCampaignsBulk: POST /v1/recalls-campaigns/bulk
        // Required: make, codes (1 to 100 codes)
        public async Task<JsonDocument> RecallsCampaignsBulk(object body)
        {
            return await PostJsonAsync("v1/recalls-campaigns/bulk", BuildBody(body, "make", "codes")).ConfigureAwait(false);
        }

        // vehicleDimensions: GET /v1/vehicle/dimensions
        // Required: exactly one of vin; plate and state (US); or year, make, model and trim
        public async Task<JsonDocument> VehicleDimensions(IDictionary<string, string> parameters)
        {
            RequireParams(parameters);
            return await GetAsync("v1/vehicle/dimensions", parameters).ConfigureAwait(false);
        }

        // vehicleClassify: POST /v1/vehicle/classify
        // Required: imageUrl (string), a public URL of an image that shows one US plate
        public async Task<JsonDocument> VehicleClassify(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                throw new ArgumentException("Missing required parameter: imageUrl");

            return await PostJsonAsync("v1/vehicle/classify", new { upload_url = imageUrl }).ConfigureAwait(false);
        }

        // vehicleTco: GET /v1/vehicle/tco
        // Required: vin, zip, annual_miles
        // Optional: years
        public async Task<JsonDocument> VehicleTco(IDictionary<string, string> parameters)
        {
            RequireParams(parameters, "vin", "zip", "annual_miles");
            return await GetAsync("v1/vehicle/tco", parameters).ConfigureAwait(false);
        }

        // collateralScore: POST /v1/vehicle/collateral-score
        // Required: vin, mileage, zip
        // Optional: loan_term_months
        public async Task<JsonDocument> CollateralScore(object body)
        {
            return await PostJsonAsync("v1/vehicle/collateral-score", BuildBody(body, "vin", "mileage", "zip")).ConfigureAwait(false);
        }

        // collateralScoreBatchSubmit: POST /v1/vehicle/collateral-score/batch
        // Required: vehicles (1 to 500, each with the CollateralScore fields)
        // Optional: webhook_url
        public async Task<JsonDocument> CollateralScoreBatchSubmit(object body)
        {
            return await PostJsonAsync("v1/vehicle/collateral-score/batch", BuildBody(body, "vehicles")).ConfigureAwait(false);
        }

        // collateralScoreBatchStatus: GET /v1/vehicle/collateral-score/batch
        // Required: batch_id
        public async Task<JsonDocument> CollateralScoreBatchStatus(IDictionary<string, string> parameters)
        {
            RequireParams(parameters, "batch_id");
            return await GetAsync("v1/vehicle/collateral-score/batch", parameters).ConfigureAwait(false);
        }

        // watchlist: GET /v1/watchlist
        // Optional: limit, cursor
        public async Task<JsonDocument> Watchlist(IDictionary<string, string>? parameters = null)
        {
            return await GetAsync("v1/watchlist", parameters ?? new Dictionary<string, string>()).ConfigureAwait(false);
        }

        // watchlistRegister: POST /v1/watchlist/register
        // Required: vins (1 to 25), events (recall_new|recall_remedy_available|value_shift), webhook_url
        // Optional: metadata, value_alert (interval_days, threshold_percent, comparison_days; needs value_shift)
        public async Task<JsonDocument> WatchlistRegister(object body)
        {
            return await PostJsonAsync("v1/watchlist/register", BuildBody(body, "vins", "events", "webhook_url")).ConfigureAwait(false);
        }

        // watchlistUnregister: DELETE /v1/watchlist/unregister
        // Required: vins (1 to 25)
        public async Task<JsonDocument> WatchlistUnregister(object body)
        {
            return await DeleteJsonAsync("v1/watchlist/unregister", BuildBody(body, "vins")).ConfigureAwait(false);
        }

        // watchlistDashboard: GET /v1/watchlist/dashboard
        public async Task<JsonDocument> WatchlistDashboard()
        {
            return await GetAsync("v1/watchlist/dashboard", new Dictionary<string, string>()).ConfigureAwait(false);
        }

        // watchlistTest: POST /v1/watchlist/test
        // Required: vin
        public async Task<JsonDocument> WatchlistTest(object body)
        {
            return await PostJsonAsync("v1/watchlist/test", BuildBody(body, "vin")).ConfigureAwait(false);
        }

        // watchlistEvents: GET /v1/watchlist/events
        // Optional: limit, cursor
        public async Task<JsonDocument> WatchlistEvents(IDictionary<string, string>? parameters = null)
        {
            return await GetAsync("v1/watchlist/events", parameters ?? new Dictionary<string, string>()).ConfigureAwait(false);
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposeHttpClient)
            {
                _httpClient.Dispose();
            }
            GC.SuppressFinalize(this);
            await Task.CompletedTask;
        }
    }
}