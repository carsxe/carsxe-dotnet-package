# 🚗 CarsXE API (.NET Package)

[![NuGet version](https://img.shields.io/nuget/v/CarsXE.svg?cacheSeconds=0)](https://www.nuget.org/packages/CarsXE)

**CarsXE** is a powerful and developer-friendly API that gives you instant access to a wide range of vehicle data. From [VIN decoding](https://carsxe.com/vehicle-specifications) and [market value](https://carsxe.com/vehicle-market-value) estimation to [vehicle history](https://carsxe.com/vehicle-history), [images](https://carsxe.com/vehicle-images), OBD code explanations, and [plate recognition](https://carsxe.com/vehicle-plate-decoder), CarsXE provides everything you need to build automotive applications at scale.

🌐 **Website:** [https://carsxe.com](https://carsxe.com)  
📄 **Docs:** [https://api.carsxe.com/docs](https://api.carsxe.com/docs)  
📦 **Products:** [History](https://carsxe.com/vehicle-history) · [Plate decoder](https://carsxe.com/vehicle-plate-decoder) · [Specs](https://carsxe.com/vehicle-specifications) · [International VIN](https://carsxe.com/international-vin-decoder) · [Images](https://carsxe.com/vehicle-images) · [Recalls](https://carsxe.com/vehicle-recalls) · [Market value](https://carsxe.com/vehicle-market-value)

To get started with the CarsXE API, follow these steps:

1. **Sign up for a CarsXE account:**
   - [Register here](https://api.carsxe.com/register)
   - Add a [payment method](https://api.carsxe.com/dashboard/billing#payment-methods) to activate your subscription and get your API key.

2. **Install the CarsXE NuGet package:**

   Run this command in your terminal:

   ```bash
   dotnet add package CarsXE
   ```

3. **Import the CarsXE API into your code:**

   ```csharp
   using carsxe;
   ```

4. **Initialize the API with your API key:**

   ```csharp
   string API_KEY = "YOUR_API_KEY";
   CarsXE carsxe = new CarsXE(API_KEY);
   ```

5. **Use the various endpoint methods provided by the API to access the data you need.**

## Usage

```csharp
string vin = "WBAFR7C57CC811956";

try
{
    var specs = carsxe.Specs(new Dictionary<string, string> { { "vin", vin } }).Result;
    Console.WriteLine("API Response:");
    Console.WriteLine(specs.RootElement.GetProperty("input").GetProperty("vin").ToString());
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
```

---

## 📚 Endpoints

The CarsXE API provides the following endpoint methods:

### `Specs` – Decode VIN & get full [vehicle specifications](https://carsxe.com/vehicle-specifications)

**Required:**

- `vin`

**Optional:**

- `deepdata`
- `disableIntVINDecoding`

**Example:**

```csharp
var vehicle = carsxe.Specs(new Dictionary<string, string> { { "vin", "WBAFR7C57CC811956" } }).Result;
```

---

### `InternationalVinDecoder` – Decode VIN with [worldwide support](https://carsxe.com/international-vin-decoder)

**Required:**

- `vin`

**Optional:**

- None

**Example:**

```csharp
var intvin = carsxe.InternationalVinDecoder(new Dictionary<string, string> { { "vin", "WF0MXXGBWM8R43240" } }).Result;
```

---

### `PlateDecoder` – Decode [license plate](https://carsxe.com/vehicle-plate-decoder) info (plate, country)

**Required:**

- `plate`
- `country` (always required except for US, where it is optional and defaults to 'US')

**Optional:**

- `state` (required for some countries, e.g. US, AU, CA)
- `district` (required for Pakistan)

> **Note:**
>
> - The `state` parameter is required only when applicable (for
>   specific countries such as US, AU, CA, etc.).
> - For Pakistan (`country='pk'`), both `state` and `district`
>   are required.

**Example:**

```csharp
var decodedPlate = carsxe.PlateDecoder(new Dictionary<string, string>
{
    { "plate", "7XER187" },
    { "state", "CA" },
    { "country", "US" }
}).Result;
```

---

### `MarketValue` – Estimate [vehicle market value](https://carsxe.com/vehicle-market-value) based on VIN

**Required:**

- `vin`

**Optional:**

- `state`
- `mileage`
- `condition`

**Example:**

```csharp
var marketvalue = carsxe.MarketValue(new Dictionary<string, string>
{
    { "vin", "WBAFR7C57CC811956" },
    { "mileage", "50000" },
    { "condition", "clean" },
    { "state", "CA" }
}).Result;
```

---

### `MarketValueV1` – Legacy market value (v1)

This is the legacy v1 endpoint (`GET /marketvalue`). It still works for existing integrations. For new code, use `MarketValue` (v2), which also supports `state`, `mileage` and `condition`.

> **Note:** This method is not in every release. In a release without it, code that calls it does not compile. To upgrade to the newest release, run `dotnet add package CarsXE`. If it is still missing, it is not published yet.

**Required:**

- `vin`

**Optional:**

- `format` — keep the default, `json`. This SDK parses JSON, so `xml` fails

**Example:**

```csharp
var marketvalueV1 = carsxe.MarketValueV1(new Dictionary<string, string> { { "vin", "WBAFR7C57CC811956" } }).Result;
```

---

### `History` – Retrieve [vehicle history](https://carsxe.com/vehicle-history)

**Required:**

- `vin`

**Optional:**

- None

**Example:**

```csharp
var history = carsxe.History(new Dictionary<string, string> { { "vin", "WBAFR7C57CC811956" } }).Result;
```

---

### `Images` – Fetch [images](https://carsxe.com/vehicle-images) by make, model, year, trim

**Required:**

- `make`
- `model`

**Optional:**

- `year`
- `trim`
- `color`
- `transparent`
- `angle`
- `photoType`
- `size`
- `license`

**Example:**

```csharp
var images = carsxe.Images(new Dictionary<string, string>
{
    { "make", "BMW" },
    { "model", "X5" },
    { "year", "2019" }
}).Result;
```

---

### `Recalls` – Get [safety recall](https://carsxe.com/vehicle-recalls) data for a VIN

**Required:**

- `vin`

**Optional:**

- None

**Example:**

```csharp
var recalls = carsxe.Recalls(new Dictionary<string, string> { { "vin", "1C4JJXR64PW696340" } }).Result;
```

---

### `RecallsYmm` – Get [safety recall](https://carsxe.com/vehicle-recalls) data by year, make, and model

**Required:**

- `year`
- `make`
- `model`

**Optional:**

- None

**Example:**

```csharp
var recallsYmm = carsxe.RecallsYmm(new Dictionary<string, string>
{
    { "year", "2026" },
    { "make", "toyota" },
    { "model", "corolla" }
}).Result;
```

---

### `RecallsBatchSubmit` – Submit up to 10,000 VINs for bulk [recall](https://carsxe.com/vehicle-recalls) checking

**Required:**

- at least one of `vins`, `csv`, or `csvUrl` in the request body

**Optional:**

- `webhookUrl`

**Example:**

```csharp
var batch = carsxe.RecallsBatchSubmit(new
{
    vins = new[] { "1HGBH41JXMN109186", "5YJSA1E26HF000001", "1C4JJXR64PW696340" },
    webhookUrl = "https://your-server.com/webhook"
}).Result;
```

---

### `RecallsBatchStatus` – Check the status of a [recall](https://carsxe.com/vehicle-recalls) batch

**Required:**

- `batchId`

**Optional:**

- None

**Example:**

```csharp
var status = carsxe.RecallsBatchStatus(new Dictionary<string, string> { { "batchId", "brb_mnablbn7_wvbaqv" } }).Result;
```

---

### `RecallsBatchResults` – Retrieve JSON results for a completed [recall](https://carsxe.com/vehicle-recalls) batch

**Required:**

- `batchId`

**Optional:**

- None

**Example:**

```csharp
var results = carsxe.RecallsBatchResults(new Dictionary<string, string> { { "batchId", "brb_mnablbn7_wvbaqv" } }).Result;
```

---

### `RecallsBatchDownload` – Download [recall](https://carsxe.com/vehicle-recalls) batch results as CSV

**Required:**

- `batchId`

**Optional:**

- None

> **Note:** This method returns CSV text (`string`), not a `JsonDocument`.

**Example:**

```csharp
var csv = carsxe.RecallsBatchDownload(new Dictionary<string, string> { { "batchId", "brb_mnablbn7_wvbaqv" } }).Result;
```

---

### `PlateImageRecognition` – Read & decode [plates](https://carsxe.com/vehicle-plate-decoder) from images

**Required:**

- `imageUrl`

**Optional:**

- None

**Example:**

<img src="https://imagedelivery.net/moyiiSImjJPI_EZVxNMBBw/f49aed53-d736-4370-f3f4-97418841c800/public" alt="Sample license plate" width="240">

```csharp
var plateimg = carsxe.PlateImageRecognition("https://imagedelivery.net/moyiiSImjJPI_EZVxNMBBw/f49aed53-d736-4370-f3f4-97418841c800/public").Result;
```

---

### `VinOcr` – Extract VINs from images using OCR

**Required:**

- `imageUrl`

**Optional:**

- None

**Example:**

```csharp
var vinocr = carsxe.VinOcr("https://imagedelivery.net/moyiiSImjJPI_EZVxNMBBw/f49aed53-d736-4370-f3f4-97418841c800/public").Result;
```

---

### `YearMakeModel` – Query vehicle by year, make, model and trim (optional)

**Required:**

- `year`
- `make`
- `model`

**Optional:**

- `trim`

**Example:**

```csharp
var yymm = carsxe.YearMakeModel(new Dictionary<string, string>
{
    { "year", "2012" },
    { "make", "BMW" },
    { "model", "5 Series" }
}).Result;
```

---

### `YmmOptions` – List years, makes, models, variants, or trims for dropdowns

**Required:**

- None

**Optional:**

- `dimension` (`years` | `makes` | `models` | `trims` | `variants`)
- `year`
- `make`
- `model`
- `trim`

**Example:**

```csharp
var years = carsxe.YmmOptions().Result;
var makes = carsxe.YmmOptions(new Dictionary<string, string> { { "year", "2026" } }).Result;
var models = carsxe.YmmOptions(new Dictionary<string, string> { { "make", "Toyota" } }).Result;
var variants = carsxe.YmmOptions(new Dictionary<string, string>
{
    { "year", "2026" },
    { "make", "Toyota" },
    { "model", "Tacoma" }
}).Result;
```

---

### `ObdCodesDecoder` – Decode OBD error/diagnostic codes

**Required:**

- `code`

**Optional:**

- None

**Example:**

```csharp
var obdcode = carsxe.ObdCodesDecoder(new Dictionary<string, string> { { "code", "P0115" } }).Result;
```

---

### `LienTheft` – Check active liens and theft records by VIN

**Required:**

- `vin`

**Optional:**

- None

**Example:**

```csharp
var lienAndTheft = carsxe.LienAndTheft(new Dictionary<string, string> { { "vin", "2C3CDXFG1FH762860" } }).Result;
```

---

> **Note:** The 14 methods below, from `RecallsCampaigns` to `WatchlistEvents`, are not in every release. In a release without them, code that calls them does not compile. To upgrade to the newest release, run `dotnet add package CarsXE`. If they are still missing, they are not published yet.

Methods for `GET` endpoints take a `Dictionary<string, string>`. Methods with a JSON body take an object, such as an anonymous type, with the field names shown below. `VehicleClassify` takes the image URL.

### `RecallsCampaigns` – Look up a manufacturer [recall campaign](https://carsxe.com/recalls-campaigns) code

`GET /v1/recalls-campaigns`

**Required:**

- `make`
- `code`

**Optional:**

- None

**Example:**

```csharp
var campaign = carsxe.RecallsCampaigns(new Dictionary<string, string>
{
    { "make", "volkswagen" },
    { "code", "37M2" }
}).Result;
```

---

### `RecallsCampaignsBulk` – Look up 1 to 100 [recall campaign](https://carsxe.com/recalls-campaigns) codes for one make

`POST /v1/recalls-campaigns/bulk`

**Required:**

- `make`
- `codes` (array of 1 to 100 codes)

**Optional:**

- None

**Example:**

```csharp
var campaigns = carsxe.RecallsCampaignsBulk(new
{
    make = "volkswagen",
    codes = new[] { "37M2", "37M3" }
}).Result;
```

---

### `VehicleDimensions` – Get measurements, parking category and weight class

`GET /v1/vehicle/dimensions`

**Required (exactly one set):**

- `vin`
- or `plate` and `state` (US)
- or `year`, `make`, `model` and `trim`

**Optional:**

- None

**Example:**

```csharp
var dimensions = carsxe.VehicleDimensions(new Dictionary<string, string> { { "vin", "3TMKB5FNXRM012539" } }).Result;
```

---

### `VehicleClassify` – Get the same dimensions data from a photo of one US plate

`POST /v1/vehicle/classify`

**Required:**

- `imageUrl` (public image URL)

**Optional:**

- None

**Example:**

```csharp
var classified = carsxe.VehicleClassify("https://example.com/us-plate.jpg").Result;
```

---

### `VehicleTco` – Project the [total cost of ownership](https://carsxe.com/vehicle-tco)

`GET /v1/vehicle/tco`

Available on request.

**Required:**

- `vin`
- `zip` (string, to keep leading zeros)
- `annual_miles`

**Optional:**

- `years`

**Example:**

```csharp
var tco = carsxe.VehicleTco(new Dictionary<string, string>
{
    { "vin", "4T1BF1FK6HU280187" },
    { "zip", "20878" },
    { "annual_miles", "12000" }
}).Result;
```

---

### `CollateralScore` – Score vehicle collateral risk for lenders

`POST /v1/vehicle/collateral-score`

Available on request.

**Required:**

- `vin`
- `mileage`
- `zip` (string, to keep leading zeros)

**Optional:**

- `loan_term_months`

**Example:**

```csharp
var loan = new { vin = "3TMKB5FNXRM012539", mileage = 42000, zip = "20878", loan_term_months = 48 };
var score = carsxe.CollateralScore(loan).Result;
```

---

### `CollateralScoreBatchSubmit` – Score 1 to 500 vehicles in one batch

`POST /v1/vehicle/collateral-score/batch`

Available on request.

**Required:**

- `vehicles` (array of objects with the `CollateralScore` parameters)

**Optional:**

- `webhook_url`

**Example:**

```csharp
var scoreBatch = carsxe.CollateralScoreBatchSubmit(new { vehicles = new[] { loan } }).Result;
```

---

### `CollateralScoreBatchStatus` – Get batch progress and results

`GET /v1/vehicle/collateral-score/batch`

Available on request.

**Required:**

- `batch_id`

**Optional:**

- None

**Example:**

```csharp
var batchId = scoreBatch.RootElement.GetProperty("batch_id").GetString()!;
var scoreResults = carsxe.CollateralScoreBatchStatus(new Dictionary<string, string> { { "batch_id", batchId } }).Result;
```

---

### `WatchlistRegister` – Monitor 1 to 25 VINs and get webhooks for recall and value changes

`POST /v1/watchlist/register`

> **Note:** VIN Watchlist endpoints work only when VIN Watchlist is available (otherwise they return 404), and your account must be on credit billing (otherwise 403).

Store the `webhook_secret` returned for each VIN. You need it to verify webhooks.

**Required:**

- `vins` (array of 1 to 25 VINs)
- `events` (array of `recall_new`, `recall_remedy_available`, `value_shift`)
- `webhook_url`

**Optional:**

- `value_alert` (object with `interval_days`, `threshold_percent`, `comparison_days`; only with `value_shift`)
- `metadata` (object)

**Example:**

```csharp
var registered = carsxe.WatchlistRegister(new
{
    vins = new[] { "1HGCV1F34LA000001" },
    events = new[] { "recall_new", "recall_remedy_available", "value_shift" },
    webhook_url = "https://example.com/webhooks/carsxe-watchlist",
    value_alert = new { interval_days = 7, threshold_percent = 8, comparison_days = 30 }
}).Result;
```

---

### `WatchlistUnregister` – Stop monitoring 1 to 25 VINs

`DELETE /v1/watchlist/unregister`

**Required:**

- `vins` (array of 1 to 25 VINs)

**Optional:**

- None

**Example:**

```csharp
var unregistered = carsxe.WatchlistUnregister(new { vins = new[] { "1HGCV1F34LA000001" } }).Result;
```

---

### `Watchlist` – List monitored VINs

`GET /v1/watchlist`

**Required:**

- None

**Optional:**

- `limit`
- `cursor` (the `next_cursor` of the previous page)

**Example:**

```csharp
var watched = carsxe.Watchlist(new Dictionary<string, string> { { "limit", "25" } }).Result;
```

---

### `WatchlistDashboard` – Get a summary of the monitored fleet

`GET /v1/watchlist/dashboard`

**Required:**

- None

**Optional:**

- None

**Example:**

```csharp
var fleet = carsxe.WatchlistDashboard().Result;
```

---

### `WatchlistTest` – Send a test webhook event for a registered VIN

`POST /v1/watchlist/test`

**Required:**

- `vin`

**Optional:**

- None

**Example:**

```csharp
var test = carsxe.WatchlistTest(new { vin = "1HGCV1F34LA000001" }).Result;
```

---

### `WatchlistEvents` – List webhook events and delivery status

`GET /v1/watchlist/events`

**Required:**

- None

**Optional:**

- `limit`
- `cursor` (the `next_cursor` of the previous page)

**Example:**

```csharp
var events = carsxe.WatchlistEvents(new Dictionary<string, string> { { "limit", "25" } }).Result;
```

---

## Async/Await Usage (Recommended)

For better performance and non-blocking operations, use async/await instead of .Result:

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using carsxe;

class Program
{
    static async Task Main(string[] args)
    {
        string API_KEY = "YOUR_API_KEY_HERE";
        await using var carsxe = new CarsXE(API_KEY);

        try
        {
            var specs = await carsxe.Specs(new Dictionary<string, string> { { "vin", "WBAFR7C57CC811956" } });
            Console.WriteLine("Year: " + specs.RootElement.GetProperty("attributes").GetProperty("year").ToString());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}
```

## Notes & Best Practices

- **Parameter requirements:** Each endpoint requires specific parameters—see the Required/Optional fields above.
- **Return values:** Responses are JsonDocument objects for easy access and manipulation using System.Text.Json. `RecallsBatchDownload` is the exception and returns CSV text as a `string`.
- **Error handling:** Use try/catch blocks to gracefully handle API errors.
- **Async operations:** Use async/await for better performance instead of blocking with .Result.
- **Resource management:** The CarsXE client implements IAsyncDisposable, so use `await using` or call DisposeAsync() when done.
- **More info:** For advanced usage and full details, visit the [official API documentation](https://api.carsxe.com/docs). Product pages live on [carsxe.com](https://carsxe.com).

---

## Overall

[CarsXE](https://carsxe.com) API provides a wide range of powerful, easy-to-use tools for accessing and integrating vehicle data into your .NET applications and services. Whether you're a developer or a business owner, you can quickly get the information you need to take your projects to the next level—without hassle or inconvenience.
