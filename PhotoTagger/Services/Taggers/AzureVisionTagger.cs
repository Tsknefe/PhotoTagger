using System.Net.Http.Headers;

namespace PhotoTagger.Services.Taggers
{
    public class AzureVisionTagger:Itagger
    {
        private readonly HttpClient _http;
        private readonly string _endpoint;
        private readonly string _key;

        // endpoint: https://<region>.api.cognitive.microsoft.com
        // apiPath:  /vision/v3.2/analyze?visualFeatures=Tags
        public AzureVisionTagger(IConfiguration cfg)
        {
            _http = new HttpClient();
            _endpoint = cfg["Vision:Endpoint"] ?? throw new InvalidOperationException("Vision:Endpoint missing");
            _key = cfg["Vision:Key"] ?? throw new InvalidOperationException("Vision:Key missing");
        }

        public async Task<IReadOnlyList<string>> GetTagsAsync(string localFilePath, CancellationToken ct = default)
        {
            var url = $"{_endpoint.TrimEnd('/')}/vision/v3.2/analyze?visualFeatures=Tags";

            using var fs = File.OpenRead(localFilePath);
            using var content = new StreamContent(fs);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Content = content;
            req.Headers.Add("Ocp-Apim-Subscription-Key", _key);

            var res = await _http.SendAsync(req, ct);
            res.EnsureSuccessStatusCode();

            var json = await res.Content.ReadFromJsonAsync<V3AnalyzeResponse>(cancellationToken: ct);
            var tags = (json?.Tags ?? new()).Where(t => t.Confidence >= 0.7).Select(t => t.Name).Distinct().ToList();
            return tags;
        }

        // minimal response model
        private sealed class V3AnalyzeResponse
        {
            public List<TagItem> Tags { get; set; } = new();
            public sealed class TagItem { public string Name { get; set; } = ""; public double Confidence { get; set; } }
        }
    }
}
    

