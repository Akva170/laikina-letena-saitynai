using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace LaikinaLetena.Api.Infrastructure;

// Metadata supplements generated DTOs and routes; exports are never edited independently.
public sealed class Lab1OpenApiTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Servers = [new() { Url = "http://localhost:5123", Description = "Vietinė Development aplinka" }];
        document.Info.Description = "Vietinis LAB 1 REST API. Shelter → Animal → FosterApplication (1:N → 1:N). " +
            "JWT galioja 15 min.; proceso paleidimas pakeičia raktą. Sąrašai rūšiuojami pagal ID; filtrai derinami AND. " +
            "Tekstai apkarpomi, U+0000 atmetamas. Nežinomi kūno laukai atmetami. Refresh / logout priklauso LAB 2.";
        var schemas = document.Components!.Schemas!;
        foreach (var name in new[] { "AnimalRequest", "AnimalResource", "AnimalPatch" })
        {
            if (!schemas.TryGetValue(name, out var animal)) { continue; }
            if (animal.Properties!["species"] is OpenApiSchema species) { species.Enum = [JsonValue.Create("dog"), JsonValue.Create("cat"), JsonValue.Create("other")]; }
            if (animal.Properties["sex"] is OpenApiSchema sex) { sex.Enum = [JsonValue.Create("female"), JsonValue.Create("male"), JsonValue.Create("unknown")]; }
        }
        if (schemas["AnimalRequest"] is OpenApiSchema animalRequest) { animalRequest.Required = new HashSet<string> { "shelterId", "name", "description" }; }
        if (schemas["ApplicationCreateRequest"] is OpenApiSchema applicationRequest) { applicationRequest.Required = new HashSet<string> { "animalId", "startDate", "endDate", "phone", "conditions" }; }
        if (schemas["ApplicationResource"].Properties!["status"] is OpenApiSchema applicationStatus)
        { applicationStatus.Enum = [JsonValue.Create("pending"), JsonValue.Create("approved"), JsonValue.Create("rejected"), JsonValue.Create("cancelled"), JsonValue.Create("completed")]; }
        if (schemas["DecisionRequest"].Properties!["status"] is OpenApiSchema decisionStatus)
        { decisionStatus.Enum = [JsonValue.Create("approved"), JsonValue.Create("rejected"), JsonValue.Create("cancelled"), JsonValue.Create("completed")]; }
        schemas["ApiProblem"] = Schema("""
            {"type":"object","properties":{"type":{"type":["string","null"]},"title":{"type":["string","null"]},"status":{"type":"integer"},"detail":{"type":["string","null"]},"instance":{"type":["string","null"]},"errors":{"type":"object","additionalProperties":{"type":"array","items":{"type":"string"}}},"traceId":{"type":"string"}}}
            """, document);
        schemas["LoginResponse"] = Schema("""
            {"type":"object","required":["accessToken","tokenType","expiresAt"],"properties":{"accessToken":{"type":"string","description":"Pasirašytas JWT su sub / role; galioja 15 min."},"tokenType":{"type":"string","const":"Bearer"},"expiresAt":{"type":"string","format":"date-time"}}}
            """, document);
        schemas["HealthResponse"] = Schema("""
            {"type":"object","required":["status"],"properties":{"status":{"type":"string","enum":["ok","ready"]}}}
            """, document);
        AddPatch("ShelterPatch", "ShelterRequest", ["name", "description", "city", "address", "email", "phone"]);
        AddPatch("AnimalPatch", "AnimalRequest", ["name", "species", "sex", "birthDate", "description", "photoUrl", "acceptingApplications"]);
        AddPatch("ApplicationPatch", "ApplicationCreateRequest", ["startDate", "endDate", "phone", "conditions"]);

        foreach (var name in new[] { "ShelterRequest", "AnimalRequest", "ApplicationCreateRequest", "DecisionRequest", "LoginRequest" })
        {
            if (schemas[name] is OpenApiSchema schema)
            {
                schema.AdditionalPropertiesAllowed = false;
                foreach (var required in schema.Required ?? new HashSet<string>())
                {
                    if (schema.Properties![required] is OpenApiSchema property && property.Type == JsonSchemaType.String && (property.MinLength ?? 0) < 1)
                    { property.MinLength = 1; }
                }
                schema.Description = name switch
                {
                    "AnimalRequest" => "shelterId > 0. Gimimo data ne ateityje; photoUrl tik HTTP(S) arba vietinis / kelias (ne //). Nenurodžius species=other, sex=unknown, acceptingApplications=true.",
                    "ApplicationCreateRequest" => "endDate > startDate, pradžia ne 0001-01-01. Savininką nustato serveris; nauja būsena pending. Praeities datos savaime nedraudžiamos.",
                    "DecisionRequest" => "pending → approved / rejected; approved → cancelled / completed. rejected / cancelled būtina netuščia reason. Patvirtinimas uždaro priėmimą; užbaigimas jo neatidaro.",
                    "LoginRequest" => "Vietinė paskyra; password tarpai išsaugomi. Pavyzdžio slaptažodis yra sintetinis ir netinka tikram prisijungimui.",
                    _ => "Visi šeši laukai privalomi; tekstai prieš validavimą apkarpomi."
                };
            }
        }
        // Every returned DTO property is serialized, including nullable values.
        foreach (var entry in schemas.Where(x => x.Key.EndsWith("Resource", StringComparison.Ordinal) || x.Key.StartsWith("PageResult", StringComparison.Ordinal) || x.Key == "ShelterSummary"))
        {
            if (entry.Value is OpenApiSchema schema) { schema.Required = schema.Properties!.Keys.ToHashSet(); }
        }

        foreach (var (path, pathItem) in document.Paths)
        {
            foreach (var (method, operation) in pathItem.Operations!)
            {
                var verb = method.ToString().ToUpperInvariant();
                var health = path.StartsWith("/health", StringComparison.Ordinal);
                var login = path == "/api/auth/login";
                var application = path.Contains("foster-applications", StringComparison.Ordinal);
                var entity = application ? "Application" : path.EndsWith("/animals", StringComparison.Ordinal) || path.StartsWith("/api/animals", StringComparison.Ordinal) ? "Animal" : "Shelter";
                var list = verb == "GET" && !path.EndsWith("/{id}", StringComparison.Ordinal) && !health;
                var secured = operation.Security?.Count > 0;
                var access = Access(path, verb);
                operation.OperationId = verb.ToLowerInvariant() + path.Replace("/", "_").Replace("{", "").Replace("}", "").Replace("-", "_");
                operation.Summary = health ? (path == "/health" ? "Proceso gyvybingumas" : "DB ir migracijų parengtis") : login ? "Vietinis prisijungimas" :
                    $"{(verb switch { "GET" => list ? "Gauti sąrašą" : "Gauti įrašą", "POST" => "Sukurti įrašą", "PATCH" => path.EndsWith("/status", StringComparison.Ordinal) ? "Priimti sprendimą" : "Dalinis keitimas", "DELETE" => "Pašalinti įrašą", _ => throw new InvalidOperationException(verb) })}: {entity}";
                operation.Description = access + (list ? " Puslapiai nuo 1, pageSize 1–100 (numatyta 20); AND filtrai, ID didėjimo tvarka. Tuščias puslapis grąžina 200. links išlaiko filtrus." : "") +
                    (path.Contains("/shelters/{shelterId}", StringComparison.Ordinal) ? " Tikrinama URL tėvo ir vaiko priklausomybė; nesusiję egzistuojantys ID → 404." : "") +
                    (verb == "PATCH" && !path.EndsWith("/status", StringComparison.Ordinal) ? " Nepateikti laukai išlieka; null panaikina tik birthDate / photoUrl. Tuščias objektas, svetimi laukai ar netinkamas tipas → 400. Tai application/json, ne JSON Patch." : "");
                foreach (var parameter in (operation.Parameters ?? []).OfType<OpenApiParameter>())
                {
                    parameter.Description = ParameterDescription(parameter.Name!);
                    parameter.Example = JsonValue.Create(parameter.Name is "pageSize" or "PageSize" ? 2 : 1);
                    var key = parameter.Name!.ToLowerInvariant();
                    parameter.Example = key switch
                    {
                        "search" => JsonValue.Create(entity == "Shelter" ? "globos" : "Amsis"),
                        "city" => JsonValue.Create("Kaunas"),
                        "species" => JsonValue.Create("dog"),
                        "sex" => JsonValue.Create("male"),
                        "status" => JsonValue.Create("pending"),
                        "acceptingapplications" => JsonValue.Create(true),
                        _ => parameter.Example
                    };
                }
                var resource = entity + "Resource";
                var example = ResourceExample(entity);
                if (health) { resource = "HealthResponse"; example = new JsonObject { ["status"] = path == "/health" ? "ok" : "ready" }; }
                else if (login) { resource = "LoginResponse"; example = JsonNode.Parse("""{"accessToken":"synthetic.jwt.example","tokenType":"Bearer","expiresAt":"2026-12-17T12:15:00Z"}"""); }
                else if (list)
                {
                    resource = "PageResultOf" + entity + "Resource";
                    var examplePath = path.Replace("{shelterId}", "1").Replace("{animalId}", "1");
                    example = new JsonObject
                    {
                        ["items"] = new JsonArray(example),
                        ["page"] = 1,
                        ["pageSize"] = 20,
                        ["totalCount"] = 1,
                        ["totalPages"] = 1,
                        ["links"] = new JsonObject { ["self"] = examplePath + "?page=1&pageSize=20", ["first"] = examplePath + "?page=1&pageSize=20", ["last"] = examplePath + "?page=1&pageSize=20" }
                    };
                }
                if (verb == "PATCH")
                {
                    var patchExample = RequestExample(path.EndsWith("/status", StringComparison.Ordinal) ? "DecisionRequest" : entity + "Patch");
                    foreach (var (key, value) in patchExample.AsObject()) { example![key == "reason" ? "decisionNote" : key] = value?.DeepClone(); }
                }
                var success = verb == "POST" && !login ? "201" : verb == "DELETE" ? "204" : "200";
                operation.Responses = new OpenApiResponses { [success] = success == "204" ? new() { Description = "Pašalinta; kūnas tuščias, Content-Type nėra." } : Response(resource, example, "application/json", "Sėkmė", document) };
                if (success == "201")
                {
                    ((OpenApiResponse)operation.Responses[success]).Headers = new Dictionary<string, IOpenApiHeader>
                    { ["Location"] = new OpenApiHeader { Description = "Sukurto resurso santykinis URI; GET grąžina tą patį įrašą.", Schema = new OpenApiSchema { Type = JsonSchemaType.String }, Example = JsonValue.Create(example!["links"]!["self"]!.GetValue<string>()) } };
                }
                var codes = new HashSet<int>();
                if (!health) { codes.UnionWith([400, 500]); }
                if (secured || login) { codes.Add(401); }
                if (secured) { codes.Add(403); }
                if (!health && !login && (!list || path.Contains('{'))) { codes.Add(404); }
                if (!login && (verb == "DELETE" || entity != "Shelter" && (verb is "POST" or "PATCH"))) { codes.Add(409); }
                if (verb is "POST" or "PATCH") { codes.Add(415); }
                if (path == "/health/ready") { codes.Add(503); }
                foreach (var code in codes.Order())
                {
                    var detail = ErrorDetail(code);
                    var problem = new JsonObject { ["status"] = code, ["title"] = code == 500 ? "Serverio klaida" : code == 503 ? "Duomenų bazė neparengta" : "Užklausa neįvykdyta" };
                    if (code != 503) { problem["instance"] = path.Replace("{shelterId}", "1").Replace("{animalId}", "1").Replace("{id}", "1"); }
                    // Challenge / unsupported-media responses have no domain detail.
                    if (code is not (415 or 503) && !(code == 401 && secured)) { problem["detail"] = code == 500 ? "Užklausos apdoroti nepavyko." : detail; }
                    operation.Responses[code.ToString()] = Response("ApiProblem", problem, "application/problem+json", detail, document);
                    if (code == 401 && secured)
                    {
                        ((OpenApiResponse)operation.Responses["401"]).Headers = new Dictionary<string, IOpenApiHeader>
                        { ["WWW-Authenticate"] = new OpenApiHeader { Schema = new OpenApiSchema { Type = JsonSchemaType.String }, Example = JsonValue.Create("Bearer"), Description = "Bearer iššūkis (kai JWT middleware atmeta prisijungimą)." } };
                    }
                }
                if (verb is "POST" or "PATCH")
                {
                    var requestSchema = login ? "LoginRequest" : path.EndsWith("/status", StringComparison.Ordinal) ? "DecisionRequest" : verb == "PATCH" ? entity + "Patch" : entity == "Application" ? "ApplicationCreateRequest" : entity + "Request";
                    var requestExample = RequestExample(requestSchema);
                    operation.RequestBody = new OpenApiRequestBody
                    {
                        Required = true,
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/json"] = new() { Schema = new OpenApiSchemaReference(requestSchema, document), Example = requestExample },
                            ["text/json"] = new() { Schema = new OpenApiSchemaReference(requestSchema, document), Example = requestExample.DeepClone() },
                            ["application/*+json"] = new() { Schema = new OpenApiSchemaReference(requestSchema, document), Example = requestExample.DeepClone() }
                        }
                    };
                }
            }
        }
        return Task.CompletedTask;

        void AddPatch(string name, string source, string[] fields)
        {
            var schema = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                MinProperties = 1,
                AdditionalPropertiesAllowed = false,
                Description = "Dalinis JSON objektas. Nė vienas atskiras laukas neprivalomas; būtinas bent vienas leidžiamas laukas. Tikrinamas su esamu įrašu sujungtas DTO.",
                Properties = fields.ToDictionary(x => x, x => schemas[source].Properties![x])
            };
            schemas[name] = schema;
        }
    }

    private static OpenApiSchema Schema(string json, OpenApiDocument document)
    {
        var schema = new OpenApiJsonReader().ReadFragment<OpenApiSchema>(JsonNode.Parse(json)!, OpenApiSpecVersion.OpenApi3_1, document, out var diagnostic);
        if (diagnostic.Errors.Count > 0) { throw new InvalidOperationException("Invalid contract schema."); }
        return schema ?? throw new InvalidOperationException("Missing contract schema.");
    }

    private static OpenApiResponse Response(string schema, JsonNode? example, string mediaType, string description, OpenApiDocument document) => new()
    {
        Description = description,
        Content = new Dictionary<string, OpenApiMediaType> { [mediaType] = new() { Schema = new OpenApiSchemaReference(schema, document), Example = example } }
    };

    private static string Access(string path, string verb)
    {
        if (path.StartsWith("/health", StringComparison.Ordinal)) { return "Vieša diagnostika, be prisijungimo. Readiness nekeičia duomenų."; }
        if (path == "/api/auth/login") { return "Vieša; email / password. Neteisingi prisijungimo duomenys → 401. Slaptažodžiai / tokenai nesaugomi eksporte."; }
        if (path.Contains("foster-applications", StringComparison.Ordinal))
        {
            return verb switch
            {
                "POST" => "Bearer JWT: tik caregiver. applicantId nustatomas serveryje.",
                "GET" => "Bearer JWT: administrator – visos; shelterStaff – savo prieglaudos; caregiver – tik savo. Svetima detalė → 403; sąrašai apribojami.",
                "PATCH" when path.EndsWith("/status", StringComparison.Ordinal) => "Bearer JWT: administrator arba savo prieglaudos shelterStaff. Viena aktyvi approved globa gyvūnui.",
                _ => "Bearer JWT: administrator arba savininkas caregiver, tik pending. Administrator gali šalinti ir kitas būsenas, išskyrus approved. shelterStaff bendras redagavimas / šalinimas neleidžiamas."
            };
        }
        if (verb == "GET") { return "Vieša operacija, Bearer nereikalingas."; }
        if (path.StartsWith("/api/shelters", StringComparison.Ordinal) && verb != "PATCH") { return "Bearer JWT: tik administrator."; }
        return "Bearer JWT: administrator arba atitinkamai prieglaudai priskirtas shelterStaff.";
    }

    private static string ParameterDescription(string name) => name.ToLowerInvariant() switch
    {
        "page" => "Puslapis nuo 1; numatyta 1. Už ribų → 200, items tuščias.",
        "pagesize" => "Puslapio dydis 1–100; numatyta 20.",
        "search" => "Vardo / pavadinimo arba aprašymo fragmentas, iki 100 simbolių; nejautru raidžių dydžiui.",
        "city" => "Tikslus miestas, iki 100 simbolių; nejautru raidžių dydžiui.",
        "species" => "dog, cat arba other.",
        "sex" => "female, male arba unknown.",
        "status" => "pending, approved, rejected, cancelled arba completed.",
        "acceptingapplications" => "Ar gyvūnui priimamos naujos paraiškos (true / false).",
        _ => "Teigiamas int64 ID. Hierarchiniame kelyje tikrinamas priklausymas tėvui; query ID filtruoja AND principu. Netinkamas skaitinis ID → 400; kelio long šablono neatitinkantis tekstas → 404."
    };

    private static string ErrorDetail(int status) => status switch
    {
        400 => "Netinkama įvestis: laukai, tipai, datos, ID, filtrai, puslapiai arba trūkstama priežastis.",
        401 => "Reikalingas galiojantis prisijungimas.",
        403 => "Veiksmas su šiuo ištekliumi neleidžiamas.",
        404 => "Išteklius nerastas nurodytoje apimtyje.",
        409 => "Veiksmas pažeistų duomenų ryšį arba būsenos apribojimą.",
        415 => "Kūnui reikalingas palaikomas JSON media tipas.",
        500 => "Užklausos apdoroti nepavyko. Netikėtas serverio sutrikimas; pasiruoštuose scenarijuose laikomas nesėkme.",
        503 => "Duomenų bazė neparengta: nepasiekiama arba yra nepritaikytų migracijų.",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    private static JsonNode RequestExample(string schema) => JsonNode.Parse(schema switch
    {
        "ShelterRequest" => """{"name":"Alytaus globos namai","description":"Laikinos globos koordinavimas Alytuje.","city":"Alytus","address":"Miško g. 5","email":"alytus@example.test","phone":"+37060012345"}""",
        "AnimalRequest" => """{"shelterId":1,"name":"Amsis","species":"dog","sex":"male","birthDate":"2022-03-01","description":"Ramus šuo, laukiantis globos.","photoUrl":null,"acceptingApplications":true}""",
        "ApplicationCreateRequest" => """{"animalId":1,"startDate":"2027-01-10","endDate":"2027-01-24","phone":"+37060012345","conditions":"Atskiras kambarys ir kasdienė priežiūra."}""",
        "ShelterPatch" => """{"city":"Marijampolė"}""",
        "AnimalPatch" => """{"name":"Amsiukas","birthDate":null}""",
        "ApplicationPatch" => """{"conditions":"Saugi namų aplinka ir kasdienė priežiūra."}""",
        "DecisionRequest" => """{"status":"rejected","reason":"Šiuo metu nėra tinkamų globos sąlygų."}""",
        "LoginRequest" => """{"email":"admin@example.test","password":"synthetic-example-only"}""",
        _ => throw new InvalidOperationException(schema)
    })!;

    private static JsonNode ResourceExample(string entity)
    {
        var request = RequestExample(entity == "Application" ? "ApplicationCreateRequest" : entity + "Request").AsObject();
        request["id"] = 1;
        request["createdAt"] = "2026-12-17T12:00:00Z";
        request["updatedAt"] = "2026-12-17T12:00:00Z";
        var route = entity switch { "Shelter" => "shelters", "Animal" => "animals", _ => "foster-applications" };
        var links = new JsonObject { ["self"] = $"/api/{route}/1" };
        if (entity == "Shelter") { links["animals"] = "/api/shelters/1/animals"; }
        if (entity == "Animal")
        {
            request["shelter"] = new JsonObject { ["id"] = 1, ["name"] = "Kauno globos namai", ["city"] = "Kaunas" };
            links["shelter"] = "/api/shelters/1";
            links["applications"] = "/api/shelters/1/animals/1/foster-applications";
        }
        if (entity == "Application")
        {
            request["applicantId"] = 4; request["status"] = "pending"; request["decisionNote"] = null;
            links["animal"] = "/api/animals/1"; links["status"] = "/api/foster-applications/1/status";
        }
        request["links"] = links;
        return request;
    }
}
