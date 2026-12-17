using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LaikinaLetena.Api.Tests;

// Checks the JSON Schema keywords used by this generated contract, not arbitrary schemas.
internal static class ContractAssertions
{
    public static void Matches(JsonNode? value, JsonNode schema, JsonNode document, string location = "$")
    {
        if (schema["$ref"] is JsonNode reference)
        {
            var target = document;
            foreach (var part in reference.GetValue<string>()[2..].Split('/'))
            { target = target[part.Replace("~1", "/").Replace("~0", "~")] ?? throw new InvalidOperationException("Unresolved reference."); }
            Matches(value, target, document, location);
            return;
        }
        if (schema["anyOf"] is JsonArray alternatives)
        {
            Assert.Contains(alternatives, candidate =>
            {
                try { Matches(value, candidate!, document, location); return true; }
                catch (Xunit.Sdk.XunitException) { return false; }
            });
            return;
        }
        var type = value is null ? "null" : value is JsonObject ? "object" : value is JsonArray ? "array" :
            value.ToJsonString() is "true" or "false" ? "boolean" : value.ToJsonString().StartsWith('"') ? "string" : "number";
        var types = schema["type"] is JsonArray array ? array.Select(x => x!.GetValue<string>()).ToArray() :
            schema["type"] is JsonNode scalar ? [scalar.GetValue<string>()] : Array.Empty<string>();
        Assert.True(types.Length == 0 || types.Contains(type) || type == "number" && types.Contains("integer") && value!.GetValue<double>() % 1 == 0, $"Schema type: {location}");
        if (schema["enum"] is JsonArray values) { Assert.Contains(values, x => JsonNode.DeepEquals(x, value)); }
        if (schema["const"] is JsonNode constant) { Assert.True(JsonNode.DeepEquals(constant, value), $"Schema const: {location}"); }
        if (value is JsonObject obj)
        {
            foreach (var required in schema["required"]?.AsArray() ?? [])
            { Assert.True(obj.ContainsKey(required!.GetValue<string>()), $"Schema required: {location}.{required.GetValue<string>()}"); }
            if (schema["minProperties"] is JsonNode min) { Assert.True(obj.Count >= min.GetValue<int>(), $"Schema minProperties: {location}"); }
            foreach (var (key, child) in obj)
            {
                if (schema["properties"]?[key] is JsonNode property) { Matches(child, property, document, location + "." + key); }
                else if (schema["additionalProperties"] is JsonObject additional) { Matches(child, additional, document, location + "." + key); }
                else { Assert.False(schema["additionalProperties"]?.ToJsonString() == "false", $"Schema additionalProperties: {location}.{key}"); }
            }
        }
        else if (value is JsonArray items && schema["items"] is JsonNode itemSchema)
        { foreach (var item in items) { Matches(item, itemSchema, document, location + "[]"); } }
        else if (type == "string")
        {
            var text = value!.GetValue<string>();
            if (schema["minLength"] is JsonNode min) { Assert.True(text.Length >= min.GetValue<int>(), $"Schema minLength: {location}"); }
            if (schema["maxLength"] is JsonNode max) { Assert.True(text.Length <= max.GetValue<int>(), $"Schema maxLength: {location}"); }
            if (schema["pattern"] is JsonNode pattern) { Assert.Matches(pattern.GetValue<string>(), text); }
            switch (schema["format"]?.GetValue<string>())
            {
                case "date": Assert.True(DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), $"Schema date: {location}"); break;
                case "date-time": Assert.True(DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out _), $"Schema date-time: {location}"); break;
                case "email": Assert.Contains("@", text); break;
            }
        }
        else if (type == "number")
        {
            var number = value!.GetValue<double>();
            if (schema["minimum"] is JsonNode min) { Assert.True(number >= min.GetValue<double>(), $"Schema minimum: {location}"); }
            if (schema["maximum"] is JsonNode max) { Assert.True(number <= max.GetValue<double>(), $"Schema maximum: {location}"); }
        }
    }

    public static JsonNode Operation(JsonNode document, string method, string path)
    {
        var template = document["paths"]!.AsObject().Single(x => Regex.IsMatch(path, "^" + Regex.Replace(x.Key, @"\{[^}]+\}", "[^/]+") + "$"));
        return template.Value![method.ToLowerInvariant()]!;
    }
}
