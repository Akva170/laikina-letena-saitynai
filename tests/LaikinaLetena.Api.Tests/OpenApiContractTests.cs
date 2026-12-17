using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace LaikinaLetena.Api.Tests;

public sealed class OpenApiContractTests
{
    [Fact]
    public async Task Generated_contract_exports_parse_validate_and_match_the_live_document()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        var live = await client.GetStringAsync("/openapi/v1.json");
        var json = JsonNode.Parse(live)!;
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(live));
        var result = await OpenApiDocument.LoadAsync(stream, "json");
        Assert.Empty(result.Diagnostic!.Errors);
        var document = result.Document!;
        Assert.Empty(document.Validate(ValidationRuleSet.GetDefaultRuleSet()));
        Assert.Equal(22, document.Paths.Count);
        Assert.Equal(31, document.Paths.Sum(x => x.Value.Operations!.Count));
        ValidateReferences(json, json);
        foreach (var (route, path) in json["paths"]!.AsObject())
        {
            foreach (var (method, operation) in path!.AsObject())
            {
                Assert.False(string.IsNullOrWhiteSpace(operation!["summary"]!.GetValue<string>()));
                Assert.False(string.IsNullOrWhiteSpace(operation["description"]!.GetValue<string>()));
                foreach (var parameter in operation["parameters"]?.AsArray() ?? [])
                {
                    Assert.NotNull(parameter!["description"]);
                    ContractAssertions.Matches(parameter["example"], parameter["schema"]!, json);
                }
                // Logout identifies the session from the Bearer token and has no body.
                if (method is "post" or "patch" && route is not ("/api/auth/logout" or "/api/auth/two-factor/setup")) { Assert.NotNull(operation["requestBody"]); }
                CheckMedia(operation["requestBody"]?["content"]);
                foreach (var (status, response) in operation["responses"]!.AsObject())
                {
                    Assert.NotNull(response!["description"]);
                    if (status == "204") { Assert.Null(response["content"]); }
                    else { Assert.NotNull(response["content"]); CheckMedia(response["content"]); }
                }
            }
        }
        foreach (var name in new[] { "ShelterPatch", "AnimalPatch", "ApplicationPatch" })
        {
            var schema = json["components"]!["schemas"]![name]!;
            Assert.True(schema["required"] is null || schema["required"]!.AsArray().Count == 0);
            Assert.Equal(1, schema["minProperties"]!.GetValue<int>());
            Assert.False(schema["additionalProperties"]!.GetValue<bool>());
        }
        using var yamlWriter = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        document.SerializeAsV31(new OpenApiYamlWriter(yamlWriter));
        var yaml = yamlWriter.ToString().Replace("\r\n", "\n") + "\n";
        var root = RepositoryRoot();
        var jsonPath = Path.Combine(root, "docs", "openapi", "lab1.openapi.json");
        var yamlPath = Path.Combine(root, "api-spec.yaml");
        if (Environment.GetEnvironmentVariable("LAIKINA_UPDATE_OPENAPI") == "1")
        {
            await File.WriteAllTextAsync(jsonPath, live.Replace("\r\n", "\n") + "\n", new UTF8Encoding(false));
            await File.WriteAllTextAsync(yamlPath, yaml, new UTF8Encoding(false));
        }
        Assert.True(JsonNode.DeepEquals(json, JsonNode.Parse(await File.ReadAllTextAsync(jsonPath))), "JSON export drift; run scripts/Update-OpenApi.ps1.");
        Assert.Equal(yaml, (await File.ReadAllTextAsync(yamlPath)).Replace("\r\n", "\n"));
        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();
        await using var yamlStream = File.OpenRead(yamlPath);
        var yamlResult = await OpenApiDocument.LoadAsync(yamlStream, "yaml", settings);
        Assert.Empty(yamlResult.Diagnostic!.Errors);
        Assert.Empty(yamlResult.Document!.Validate(ValidationRuleSet.GetDefaultRuleSet()));
        var roundTrip = JsonNode.Parse(await yamlResult.Document!.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1));
        var normalized = JsonNode.Parse(await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1));
        Assert.True(JsonNode.DeepEquals(normalized, roundTrip), "YAML / JSON semantic drift.");

        void CheckMedia(JsonNode? content)
        {
            if (content is null) { return; }
            foreach (var (_, media) in content.AsObject())
            {
                Assert.NotNull(media!["example"]);
                ContractAssertions.Matches(media["example"], media["schema"]!, json);
            }
        }
    }

    private static void ValidateReferences(JsonNode? node, JsonNode document)
    {
        if (node is JsonObject obj)
        {
            if (obj["$ref"] is JsonNode reference)
            {
                Assert.StartsWith("#/", reference.GetValue<string>());
                var target = document;
                foreach (var part in reference.GetValue<string>()[2..].Split('/'))
                { target = target[part.Replace("~1", "/").Replace("~0", "~")]; Assert.NotNull(target); }
            }
            foreach (var (_, child) in obj) { ValidateReferences(child, document); }
        }
        if (node is JsonArray array) { foreach (var child in array) { ValidateReferences(child, document); } }
    }

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LaikinaLetena.slnx"))) { directory = directory.Parent; }
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
