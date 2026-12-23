using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LaikinaLetena.Api.Infrastructure;

public static class RequestBodies
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static T Validate<T>(T value) where T : class
    {
        foreach (var property in typeof(T).GetProperties().Where(x => x.PropertyType == typeof(string) && x.CanWrite))
        {
            if (property.GetValue(value) is string text)
            {
                if (text.Contains('\0')) { throw ApiException.Invalid("Tekste negali būti nulinio simbolio."); }
                // Passwords retain whitespace; ordinary form fields are normalized.
                if (property.Name != "Password") { property.SetValue(value, text.Trim()); }
            }
        }
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(value, new ValidationContext(value), errors, true))
        {
            throw ApiException.Invalid(string.Join(" ", errors.Select(x => x.ErrorMessage)));
        }
        return value;
    }

    public static T Merge<T>(T current, JsonElement patch, params string[] allowed) where T : class
    {
        // Dalinis PATCH: pakeiciami tik leistini pateikti laukai, kiti lieka tokie patys.
        // Tai paprastas JSON objektas, ne JSON Patch operaciju masyvas.
        if (patch.ValueKind != JsonValueKind.Object || !patch.EnumerateObject().Any())
        {
            throw ApiException.Invalid("PATCH turi būti netuščias JSON objektas.");
        }
        var merged = JsonSerializer.SerializeToNode(current, Options)!.AsObject();
        foreach (var item in patch.EnumerateObject())
        {
            if (!allowed.Contains(item.Name, StringComparer.Ordinal))
            {
                throw ApiException.Invalid($"Laukas {item.Name} negali būti keičiamas.");
            }
            merged[item.Name] = JsonNode.Parse(item.Value.GetRawText());
        }
        try { return Validate(merged.Deserialize<T>(Options) ?? throw ApiException.Invalid("Netinkamas JSON.")); }
        catch (JsonException) { throw ApiException.Invalid("Netinkamas lauko tipas arba reikšmė."); }
    }

    public static void Positive(long id)
    {
        if (id <= 0) { throw ApiException.Invalid("ID turi būti teigiamas."); }
    }
}
