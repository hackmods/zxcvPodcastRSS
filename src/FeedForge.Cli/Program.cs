using System.CommandLine;
using System.Net.Http.Headers;
using System.Net.Http.Json;

var baseOption = new Option<string>("--base-url", () => "http://localhost:5080", "FeedForge API base URL");
var keyOption = new Option<string?>("--api-key", "API key (Bearer ff_live_...)");

var root = new RootCommand("FeedForge CLI — manage personal podcast feeds");
root.AddGlobalOption(baseOption);
root.AddGlobalOption(keyOption);

var feeds = new Command("feeds", "List feeds");
feeds.SetHandler(async (baseUrl, apiKey) =>
{
    using var client = CreateClient(baseUrl, apiKey);
    Console.WriteLine(await client.GetStringAsync("/api/v1/feeds"));
}, baseOption, keyOption);
root.AddCommand(feeds);

var createFeed = new Command("create-feed", "Create a feed");
var titleArg = new Argument<string>("title");
createFeed.AddArgument(titleArg);
createFeed.SetHandler(async (baseUrl, apiKey, title) =>
{
    using var client = CreateClient(baseUrl, apiKey);
    using var content = JsonContent.Create(new Dictionary<string, string?>
    {
        ["title"] = title,
        ["author"] = "FeedForge CLI",
        ["ownerName"] = "FeedForge CLI",
        ["ownerEmail"] = "cli@example.com",
        ["description"] = title,
        ["language"] = "en-us",
        ["explicit"] = "no"
    });
    var response = await client.PostAsync("/api/v1/feeds", content);
    response.EnsureSuccessStatusCode();
    Console.WriteLine(await response.Content.ReadAsStringAsync());
}, baseOption, keyOption, titleArg);
root.AddCommand(createFeed);

var ingest = new Command("ingest", "Ingest a URL into a feed");
var ingestFeedId = new Argument<Guid>("feedId");
var providerOpt = new Option<string>("--provider", () => "youtube");
var urlArg = new Argument<string>("url");
ingest.AddArgument(ingestFeedId);
ingest.AddArgument(urlArg);
ingest.AddOption(providerOpt);
ingest.SetHandler(async (baseUrl, apiKey, feedId, url, provider) =>
{
    using var client = CreateClient(baseUrl, apiKey);
    var response = await client.PostAsJsonAsync($"/api/v1/feeds/{feedId}/ingest", new { provider, url });
    response.EnsureSuccessStatusCode();
    Console.WriteLine(await response.Content.ReadAsStringAsync());
}, baseOption, keyOption, ingestFeedId, urlArg, providerOpt);
root.AddCommand(ingest);

var upload = new Command("upload", "Upload a local audio file");
var uploadFeedId = new Argument<Guid>("feedId");
var fileArg = new Argument<FileInfo>("file");
upload.AddArgument(uploadFeedId);
upload.AddArgument(fileArg);
upload.SetHandler(async (baseUrl, apiKey, feedId, file) =>
{
    using var client = CreateClient(baseUrl, apiKey);
    await using var stream = file.OpenRead();
    using var content = new MultipartFormDataContent();
    var fileContent = new StreamContent(stream);
    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    content.Add(fileContent, "file", file.Name);
    content.Add(new StringContent(Path.GetFileNameWithoutExtension(file.Name)), "title");
    var response = await client.PostAsync($"/api/v1/feeds/{feedId}/uploads", content);
    response.EnsureSuccessStatusCode();
    Console.WriteLine(await response.Content.ReadAsStringAsync());
}, baseOption, keyOption, uploadFeedId, fileArg);
root.AddCommand(upload);

var rss = new Command("rss", "Print RSS XML for a feed");
var rssFeedId = new Argument<Guid>("feedId");
var tokenOpt = new Option<string>("--token", () => "demo-feed-token");
rss.AddArgument(rssFeedId);
rss.AddOption(tokenOpt);
rss.SetHandler(async (baseUrl, feedId, token) =>
{
    using var client = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
    Console.WriteLine(await client.GetStringAsync($"api/v1/feeds/{feedId}/rss.xml?token={Uri.EscapeDataString(token)}"));
}, baseOption, rssFeedId, tokenOpt);
root.AddCommand(rss);

var job = new Command("job", "Get ingest job status");
var jobIdArg = new Argument<Guid>("jobId");
job.AddArgument(jobIdArg);
job.SetHandler(async (baseUrl, apiKey, jobId) =>
{
    using var client = CreateClient(baseUrl, apiKey);
    Console.WriteLine(await client.GetStringAsync($"/api/v1/jobs/{jobId}"));
}, baseOption, keyOption, jobIdArg);
root.AddCommand(job);

return await root.InvokeAsync(args);

static HttpClient CreateClient(string baseUrl, string? apiKey)
{
    var client = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    return client;
}
