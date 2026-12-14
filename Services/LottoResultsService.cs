using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LotterySimulator.Services;

/// <summary>The winning and supplementary numbers from the two most recent draws of one game.</summary>
public sealed record RecentDraws(
    int[] LatestPrimary,
    int[] LatestSecondary,
    int[] PreviousPrimary,
    int[] PreviousSecondary,
    int LatestDrawNumber,
    int PreviousDrawNumber,
    DateTime LatestDrawDate,
    DateTime PreviousDrawDate)
{
    public int[] Latest => LatestPrimary.Concat(LatestSecondary).ToArray();
    public int[] Previous => PreviousPrimary.Concat(PreviousSecondary).ToArray();
}

/// <summary>
/// Fetches recent results from The Lott's public results endpoint, the same data
/// used by https://www.thelott.com/tattslotto/results.
/// </summary>
public sealed class LottoResultsService
{
    private const string Url = "https://data.api.thelott.com/sales/vmax/web/data/lotto/latestresults";
    private static readonly HttpClient Client = CreateClient();
    private static readonly JsonSerializerOptions RequestJsonOptions = new() { PropertyNamingPolicy = null };

    private static HttpClient CreateClient()
    {
        var handler = new WinHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        client.DefaultRequestHeaders.Referrer = new Uri("https://www.thelott.com/");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Origin", "https://www.thelott.com");
        return client;
    }

    public static LottoResultsService Instance { get; } = new();

    public async Task<RecentDraws> FetchRecentAsync(string productId, CancellationToken cancellationToken = default)
    {
        string json = System.Text.Json.JsonSerializer.Serialize(new
        {
            CompanyId = "NTLotteries",
            MaxDrawCountPerProduct = 2,
            OptionalProductFilter = new[] { productId },
        }, RequestJsonOptions);

        var content = new StringContent(json, System.Text.Encoding.UTF8);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, Url)
        {
            Content = content,
            Version = System.Net.HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
        };

        HttpResponseMessage response = await Client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"{(int)response.StatusCode} {response.ReasonPhrase} (request HTTP {request.Version}, response HTTP {response.Version})");

        ResultsResponse? result = await response.Content.ReadFromJsonAsync<ResultsResponse>(cancellationToken);
        if (result is null || !result.Success || result.DrawResults.Count == 0)
            throw new InvalidOperationException("The Lott returned no results for this game.");

        DrawResult latest = result.DrawResults[0];
        DrawResult? previous = result.DrawResults.Count > 1 ? result.DrawResults[1] : null;

        return new RecentDraws(
            Clean(latest.PrimaryNumbers),
            Clean(latest.SecondaryNumbers),
            previous is null ? Array.Empty<int>() : Clean(previous.PrimaryNumbers),
            previous is null ? Array.Empty<int>() : Clean(previous.SecondaryNumbers),
            latest.DrawNumber,
            previous?.DrawNumber ?? 0,
            latest.DrawDate,
            previous?.DrawDate ?? default);
    }

    private static int[] Clean(IEnumerable<int> numbers) => numbers.Where(n => n > 0).Order().ToArray();

    private sealed class ResultsResponse
    {
        [JsonPropertyName("DrawResults")]
        public List<DrawResult> DrawResults { get; set; } = new();

        [JsonPropertyName("Success")]
        public bool Success { get; set; }
    }

    private sealed class DrawResult
    {
        [JsonPropertyName("ProductId")]
        public string ProductId { get; set; } = string.Empty;

        [JsonPropertyName("DrawNumber")]
        public int DrawNumber { get; set; }

        [JsonPropertyName("DrawDate")]
        public DateTime DrawDate { get; set; }

        [JsonPropertyName("PrimaryNumbers")]
        public List<int> PrimaryNumbers { get; set; } = new();

        [JsonPropertyName("SecondaryNumbers")]
        public List<int> SecondaryNumbers { get; set; } = new();
    }
}
