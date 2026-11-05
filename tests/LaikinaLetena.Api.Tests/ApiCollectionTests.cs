using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit.Abstractions;

namespace LaikinaLetena.Api.Tests;

public sealed class ApiCollectionTests(ITestOutputHelper output) : ApiTestBase
{
    protected override bool UseRealHttp => true;

    [Fact]
    public async Task Collection_runs_all_requests_over_Kestrel_with_an_isolated_PostgreSQL_schema()
    {
        using var collection = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "api", "lab1.postman_collection.json")));
        var variables = new Dictionary<string, string>
        {
            ["baseUrl"] = Client.BaseAddress!.ToString().TrimEnd('/'),
            ["passwordJson"] = JsonSerializer.Serialize(Database.Password)
        };
        string Expand(string value) => Regex.Replace(value, @"\{\{(\w+)\}\}", match => variables[match.Groups[1].Value]);
        var operations = new HashSet<string>();
        var count = 0;
        foreach (var item in collection.RootElement.GetProperty("item").EnumerateArray())
        {
            var request = item.GetProperty("request");
            var url = Expand(request.GetProperty("url").GetString()!);
            using var message = new HttpRequestMessage(new HttpMethod(request.GetProperty("method").GetString()!), url);
            foreach (var header in request.GetProperty("header").EnumerateArray())
            {
                var key = header.GetProperty("key").GetString()!;
                if (key != "Content-Type") { message.Headers.Add(key, Expand(header.GetProperty("value").GetString()!)); }
            }
            if (request.TryGetProperty("body", out var body))
            {
                message.Content = new StringContent(Expand(body.GetProperty("raw").GetString()!), Encoding.UTF8, "application/json");
            }
            using var response = await Client.SendAsync(message);
            var verification = item.GetProperty("x-verification");
            var expectedStatus = verification.GetProperty("status").GetInt32();
            Assert.True((int)response.StatusCode == expectedStatus, $"{item.GetProperty("name").GetString()}: expected {expectedStatus}, received {(int)response.StatusCode}.");
            foreach (var capture in verification.GetProperty("capture").EnumerateObject())
            {
                using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                variables[capture.Name] = result.RootElement.GetProperty(capture.Value.GetString()!).ToString();
            }
            if (response.StatusCode == HttpStatusCode.NoContent) { Assert.Empty(await response.Content.ReadAsByteArrayAsync()); }
            if (expectedStatus >= 400) { Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType); }
            var path = new Uri(url).AbsolutePath;
            operations.Add(message.Method + " " + Regex.Replace(path, @"/\d+(?=/|$)", "/{}"));
            output.WriteLine($"{++count:D2}: {message.Method} {path} -> {(int)response.StatusCode}");
        }
        using var specification = JsonDocument.Parse(await Client.GetStringAsync("/openapi/v1.json"));
        foreach (var path in specification.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var method in path.Value.EnumerateObject().Where(x => x.Name is "get" or "post" or "patch" or "delete"))
            {
                var normalized = Regex.Replace(path.Name, @"\{[^}]+\}", "{}");
                Assert.Contains(method.Name.ToUpperInvariant() + " " + normalized, operations);
            }
        }
        Assert.Equal(40, count);
        foreach (var path in new[] { "/api/shelters", "/api/animals", "/api/foster-applications" })
        {
            var paths = specification.RootElement.GetProperty("paths");
            Assert.True(paths.GetProperty(path).GetProperty("post").GetProperty("responses").TryGetProperty("201", out _));
            Assert.True(paths.GetProperty(path + "/{id}").GetProperty("delete").GetProperty("responses").TryGetProperty("204", out _));
        }
        output.WriteLine("40 requests passed; every OpenAPI operation covered; tokens and passwords omitted.");
    }
}
