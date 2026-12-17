using System.Net;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Xunit.Abstractions;

namespace LaikinaLetena.Api.Tests;

public sealed class ApiCollectionTests(ITestOutputHelper output) : ApiTestBase
{
    protected override bool UseRealHttp => true;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Collection_runs_all_requests_over_Kestrel_with_an_isolated_PostgreSQL_schema(bool demoOnly)
    {
        using var collection = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "api", "lab1.postman_collection.json")));
        var all = collection.RootElement.GetProperty("item").EnumerateArray().ToArray();
        var selected = all.Where(x => !demoOnly || x.GetProperty("x-setup").GetBoolean() || x.GetProperty("x-demo").GetBoolean()).ToArray();
        var contract = JsonNode.Parse(await Client.GetStringAsync("/openapi/v1.json"))!;
        var timer = new Stopwatch();
        var setupTimer = Stopwatch.StartNew();
        var delay = demoOnly && int.TryParse(Environment.GetEnvironmentVariable("LAIKINA_DEMO_DELAY_MS"), out var configured) ? configured : 0;
        Assert.InRange(delay, 0, 2000);
        var variables = new Dictionary<string, string>
        {
            ["baseUrl"] = Client.BaseAddress!.ToString().TrimEnd('/'),
            ["passwordJson"] = JsonSerializer.Serialize(Database.Password),
            // Postman sets these in the [L2] registration pre-request script; the replay supplies equivalent values.
            ["registerEmail"] = $"l2-{Guid.NewGuid():N}@example.test",
            ["registerPasswordJson"] = JsonSerializer.Serialize("L2-" + Guid.NewGuid())
        };
        string Expand(string value) => Regex.Replace(value, @"\{\{(\w+)\}\}", match => variables[match.Groups[1].Value]);
        var operations = new HashSet<string>();
        var coreOperations = new HashSet<string>();
        var count = 0;
        foreach (var item in selected)
        {
            var isDemo = item.GetProperty("x-demo").GetBoolean();
            if (isDemo && !timer.IsRunning) { setupTimer.Stop(); timer.Start(); }
            var request = item.GetProperty("request");
            // Postman computes these with crypto-js in the pre-request script; the replay uses the same RFC 6238 parameters.
            if (item.TryGetProperty("x-totp", out var totp))
            {
                var secret = TwoFactorTests.FromBase32(variables["totpSecret"]);
                variables["totpCode"] = totp.GetString() switch
                {
                    "current" => TwoFactorTests.Code(secret),
                    "next" => TwoFactorTests.Code(secret, 1),
                    "wrong" => TwoFactorTests.WrongCode(secret),
                    var mode => throw new InvalidOperationException("Unknown x-totp mode " + mode)
                };
            }
            var url = Expand(request.GetProperty("url").GetString()!);
            using var message = new HttpRequestMessage(new HttpMethod(request.GetProperty("method").GetString()!), url);
            var mediaType = "application/json";
            foreach (var header in request.GetProperty("header").EnumerateArray())
            {
                var key = header.GetProperty("key").GetString()!;
                if (key == "Content-Type") { mediaType = header.GetProperty("value").GetString()!; }
                else { message.Headers.Add(key, Expand(header.GetProperty("value").GetString()!)); }
            }
            if (request.TryGetProperty("body", out var body))
            {
                message.Content = new StringContent(Expand(body.GetProperty("raw").GetString()!), Encoding.UTF8, mediaType);
            }
            using var response = await Client.SendAsync(message);
            var verification = item.GetProperty("x-verification");
            var expectedStatus = verification.GetProperty("status").GetInt32();
            Assert.True((int)response.StatusCode == expectedStatus, $"{item.GetProperty("name").GetString()}: expected {expectedStatus}, received {(int)response.StatusCode}.");
            Assert.True((int)response.StatusCode < 500);
            var path = new Uri(url).AbsolutePath;
            if (expectedStatus != 204 && !path.StartsWith("/openapi", StringComparison.Ordinal))
            {
                var operation = ContractAssertions.Operation(contract, message.Method.Method, path);
                var result = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
                var actualType = response.Content.Headers.ContentType!.MediaType!;
                Assert.Equal(expectedStatus >= 400 ? "application/problem+json" : "application/json", actualType);
                var schema = operation["responses"]![expectedStatus.ToString()]!["content"]![actualType]!["schema"]!;
                ContractAssertions.Matches(result, schema, contract);
                if (expectedStatus >= 400)
                {
                    Assert.Equal(expectedStatus, result["status"]!.GetValue<int>());
                    Assert.False(string.IsNullOrWhiteSpace(result["title"]!.GetValue<string>()));
                    if (result["instance"] is JsonNode instance) { Assert.Equal(path, instance.GetValue<string>()); }
                    if (expectedStatus == 401) { Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString()); }
                }
                else if (path.StartsWith("/api/auth/", StringComparison.Ordinal) || path.StartsWith("/api/users", StringComparison.Ordinal))
                {
                    CheckAuthResult(path, message.Method.Method, result, response, request, Expand);
                }
                else if (result["links"] is not null)
                {
                    if (result["items"] is JsonArray page)
                    {
                        Assert.True(page.Count <= result["pageSize"]!.GetValue<int>());
                        Assert.Equal((int)Math.Ceiling(result["totalCount"]!.GetValue<int>() / (double)result["pageSize"]!.GetValue<int>()), result["totalPages"]!.GetValue<int>());
                        foreach (var link in new[] { "self", "first", "last" }) { Assert.Contains("page=", result["links"]![link]!.GetValue<string>()); }
                        foreach (var resource in page) { CheckResource(resource!); }
                    }
                    else
                    {
                        CheckResource(result);
                        if (request.TryGetProperty("body", out var inputBody))
                        {
                            foreach (var (key, value) in JsonNode.Parse(Expand(inputBody.GetProperty("raw").GetString()!))!.AsObject())
                            { Assert.True(JsonNode.DeepEquals(value, result[key == "reason" ? "decisionNote" : key]), $"Request field was not applied: {key}"); }
                        }
                        if (expectedStatus == 201)
                        {
                            Assert.Equal(result["links"]!["self"]!.GetValue<string>(), response.Headers.Location!.ToString());
                        }
                    }
                }
            }
            foreach (var capture in verification.GetProperty("capture").EnumerateObject())
            {
                using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                var captured = result.RootElement;
                foreach (var part in capture.Value.GetString()!.Split('.'))
                {
                    captured = int.TryParse(part, out var index) ? captured[index] : captured.GetProperty(part);
                }
                variables[capture.Name] = captured.ToString();
            }
            if (response.StatusCode == HttpStatusCode.NoContent) { Assert.Empty(await response.Content.ReadAsByteArrayAsync()); Assert.Null(response.Content.Headers.ContentType); }
            if (expectedStatus >= 400) { Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType); }
            var normalized = message.Method + " " + Regex.Replace(path, @"/\d+(?=/|$)", "/{}");
            operations.Add(normalized);
            if (item.GetProperty("x-demo-core").GetBoolean()) { coreOperations.Add(normalized); }
            output.WriteLine($"{++count:D2}: {message.Method} {path} -> {(int)response.StatusCode}");
            if (demoOnly && isDemo && count < selected.Length && delay > 0) { await Task.Delay(delay); }
        }
        timer.Stop();
        Assert.Equal(15, coreOperations.Count);
        Assert.Equal(selected.Length, count);
        if (demoOnly)
        {
            Assert.Equal(17, selected.Count(x => x.GetProperty("x-demo").GetBoolean()));
            output.WriteLine($"Mode=demo; requests={count}; core=15; setup_ms={setupTimer.Elapsed.TotalMilliseconds:F1}; scenario_ms={timer.Elapsed.TotalMilliseconds:F1}; delay_ms={delay}. .NET HTTP replay; Postman JavaScript NOT executed.");
            return;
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
        Assert.Equal(all.Length, count);
        foreach (var path in new[] { "/api/shelters", "/api/animals", "/api/foster-applications" })
        {
            var paths = specification.RootElement.GetProperty("paths");
            Assert.True(paths.GetProperty(path).GetProperty("post").GetProperty("responses").TryGetProperty("201", out _));
            Assert.True(paths.GetProperty(path + "/{id}").GetProperty("delete").GetProperty("responses").TryGetProperty("204", out _));
        }
        output.WriteLine($"{count} requests passed; every OpenAPI operation covered; tokens and passwords omitted. .NET HTTP replay; Postman JavaScript NOT executed.");
    }

    private static void CheckAuthResult(string path, string method, JsonNode result, HttpResponseMessage response,
        JsonElement request, Func<string, string> expand)
    {
        if (path is "/api/auth/login" or "/api/auth/refresh")
        {
            Assert.Equal("Bearer", result["tokenType"]!.GetValue<string>());
            Assert.Equal(3, result["accessToken"]!.GetValue<string>().Split('.').Length);
            Assert.Equal(43, result["refreshToken"]!.GetValue<string>().Length);
            Assert.True(response.Headers.CacheControl!.NoStore);
            return;
        }
        if (path.StartsWith("/api/auth/two-factor/", StringComparison.Ordinal))
        {
            Assert.True(response.Headers.CacheControl!.NoStore);
            if (path.EndsWith("/setup", StringComparison.Ordinal))
            {
                Assert.Matches("^[A-Z2-7]{32}$", result["secret"]!.GetValue<string>());
                Assert.Contains("secret=" + result["secret"], result["otpauthUri"]!.GetValue<string>());
            }
            else
            {
                var codes = result["recoveryCodes"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray();
                Assert.Equal(10, codes.Distinct().Count());
            }
            return;
        }
        foreach (var user in result["items"] as JsonArray ?? [result])
        {
            Assert.True(user!["id"]!.GetValue<long>() > 0);
            Assert.Contains(user["role"]!.GetValue<string>(), new[] { "administrator", "shelterStaff", "caregiver" });
            Assert.Equal(user["role"]!.GetValue<string>() == "shelterStaff", user["shelterId"] is not null);
            Assert.DoesNotContain("password", user.ToJsonString(), StringComparison.OrdinalIgnoreCase);
        }
        if (path == "/api/auth/me") { Assert.Equal("/api/auth/me", result["links"]!["self"]!.GetValue<string>()); }
        if ((int)response.StatusCode == 201)
        {
            Assert.Equal("caregiver", result["role"]!.GetValue<string>());
            Assert.Equal(result["links"]!["self"]!.GetValue<string>(), response.Headers.Location!.ToString());
        }
        if (method == "PATCH")
        {
            var input = JsonNode.Parse(expand(request.GetProperty("body").GetProperty("raw").GetString()!))!;
            Assert.Equal(input["role"]!.GetValue<string>(), result["role"]!.GetValue<string>());
            Assert.True(JsonNode.DeepEquals(input["shelterId"], result["shelterId"]), "Role assignment shelterId was not applied.");
        }
    }

    private static void CheckResource(JsonNode resource)
    {
        Assert.True(resource["id"]!.GetValue<long>() > 0);
        Assert.StartsWith("/api/", resource["links"]!["self"]!.GetValue<string>());
        if (resource["shelterId"] is JsonNode shelterId)
        {
            Assert.Equal(shelterId.GetValue<long>(), resource["shelter"]!["id"]!.GetValue<long>());
            Assert.False(string.IsNullOrWhiteSpace(resource["shelter"]!["city"]!.GetValue<string>()));
            Assert.Equal("/api/shelters/" + shelterId, resource["links"]!["shelter"]!.GetValue<string>());
        }
        if (resource["applicantId"] is not null)
        {
            Assert.True(DateOnly.Parse(resource["endDate"]!.GetValue<string>()) > DateOnly.Parse(resource["startDate"]!.GetValue<string>()));
            Assert.Equal("/api/animals/" + resource["animalId"], resource["links"]!["animal"]!.GetValue<string>());
        }
    }
}
