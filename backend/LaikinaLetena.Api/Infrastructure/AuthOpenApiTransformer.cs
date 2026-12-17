using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace LaikinaLetena.Api.Infrastructure;

// LAB 2 authentication and user administration metadata; runs after Lab1OpenApiTransformer on the same live document.
public sealed class AuthOpenApiTransformer : IOpenApiDocumentTransformer
{
    public static bool Handles(string path) =>
        path.StartsWith("/api/auth/", StringComparison.Ordinal) || path.StartsWith("/api/users", StringComparison.Ordinal);

    private sealed record Spec(string Summary, string Description, string Success, string? Resource, string? Example,
        string? Request, int[] Errors);

    private static readonly Dictionary<(string Path, string Verb), Spec> Operations = new()
    {
        [("/api/auth/register", "POST")] = new("Registracija",
            "Vieša. Sukuria tik caregiver paskyrą; role, shelterId ir kiti nenumatyti laukai → 400. El. paštas normalizuojamas mažosiomis raidėmis; dublikatas → 409. Tokenai neišduodami – prisijungti per login.",
            "201", "UserResource", "me", "RegisterRequest", [400, 409, 415, 500]),
        [("/api/auth/login", "POST")] = new("Prisijungimas",
            "Vieša. Sukuria naują sesiją: access JWT (HS256, 15 min., claims sub / role / sid / jti) ir neskaidrų 7 d. refresh tokeną. Neteisingi duomenys → 401. Jei paskyroje įjungtas 2FA, kartu būtinas twoFactorCode (6 skaitmenys iš programėlės) arba vienkartinis recoveryCode; be jo ar su neteisingu / jau panaudotu kodu → 401 su twoFactorRequired: true. Po 5 neteisingų 2FA bandymų 2FA tikrinimas 5 min. blokuojamas → 429 su Retry-After. Cache-Control: no-store.",
            "200", "TokenResponse", "tokens", "LoginRequest", [400, 401, 415, 429, 500]),
        [("/api/auth/refresh", "POST")] = new("Žetonų atnaujinimas",
            "Vieša, slaptažodžio nereikia. Kiekvienas sėkmingas refresh rotuoja: senas refresh tokenas tampa panaudotu, išduodama nauja pora. Nežinomas, pasibaigęs ar atšauktos sesijos tokenas → 401. Pakartotinai pateiktas jau panaudotas tokenas (taip pat lygiagreti antra užklausa) → 401 ir visa sesija atšaukiama.",
            "200", "TokenResponse", "tokens", "RefreshRequest", [400, 401, 415, 500]),
        [("/api/auth/logout", "POST")] = new("Atsijungimas",
            "Bearer JWT. Atšaukia dabartinę sesiją (sid): jos refresh grandinė ir visi tos sesijos access JWT iškart atmetami (401). Kitos naudotojo sesijos nekeičiamos. Kūnas nenaudojamas.",
            "204", null, null, null, [401, 500]),
        [("/api/auth/me", "GET")] = new("Prisijungusio naudotojo profilis",
            "Bearer JWT, bet kuri rolė. ID ir rolė imami iš patikrinto tokeno ir aktyvios sesijos; slaptažodžio hash negrąžinamas.",
            "200", "UserResource", "me", null, [401, 500]),
        [("/api/users", "GET")] = new("Gauti sąrašą: User",
            "Bearer JWT: tik administrator. Puslapiai nuo 1, pageSize 1–100 (numatyta 20); filtrai role ir shelterId derinami AND, ID didėjimo tvarka.",
            "200", "PageResultOfUserResource", "users", null, [400, 401, 403, 500]),
        [("/api/users/{id}/role", "PATCH")] = new("Priskirti rolę: User",
            "Bearer JWT: tik administrator. shelterStaff reikalauja esamos shelterId; administrator / caregiver – shelterId nenurodomas. Savo rolės keisti negalima (409). Pakeitus rolę ar prieglaudą, visos to naudotojo sesijos atšaukiamos ir reikia prisijungti iš naujo.",
            "200", "UserResource", "user", "RoleAssignmentRequest", [400, 401, 403, 404, 409, 415, 500]),
        [("/api/auth/two-factor/setup", "POST")] = new("2FA nustatymas",
            "Bearer JWT, bet kuri rolė. Sugeneruoja naują 160 bitų TOTP paslaptį (RFC 6238: SHA1, 6 skaitmenys, 30 s) ir grąžina ją base32 bei otpauth:// URI pavidalu įvedimui į autentifikavimo programėlę. 2FA dar neįjungiamas; pakartotinis kvietimas pakeičia laukiančią paslaptį. Jau įjungus → 409. Kūnas nenaudojamas. Cache-Control: no-store.",
            "200", "TwoFactorSetupResponse", "setup", null, [401, 409, 500]),
        [("/api/auth/two-factor/enable", "POST")] = new("2FA įjungimas",
            "Bearer JWT. Patvirtina programėlės kodu laukiančią paslaptį ir įjungia 2FA. Grąžina 10 vienkartinių atsarginių kodų – jie rodomi tik kartą, serveryje saugomi tik hash. Kitos naudotojo sesijos atšaukiamos; dabartinė lieka. Neteisingas kodas → 400; nustatymas nepradėtas ar 2FA jau įjungtas → 409. Cache-Control: no-store.",
            "200", "RecoveryCodesResponse", "recovery", "TwoFactorCodeRequest", [400, 401, 409, 415, 500]),
        [("/api/auth/two-factor/disable", "POST")] = new("2FA išjungimas",
            "Bearer JWT. Reikalingas slaptažodis ir lygiai vienas: dabartinis twoFactorCode arba recoveryCode – vien pavogto access tokeno nepakanka. Neteisingi duomenys → 400 ir skaičiuojami į tą patį 5 bandymų limitą (→ 429). 2FA neįjungtas → 409. Sėkmė pašalina paslaptį ir atsarginius kodus.",
            "204", null, null, "TwoFactorDisableRequest", [400, 401, 409, 415, 429, 500])
    };

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        var schemas = document.Components!.Schemas!;
        Strict(schemas, "RegisterRequest", ["name", "email", "password"], "Vieša registracija. password 12–128 simbolių, tarpai išsaugomi. Rolės / prieglaudos laukų nėra.");
        Strict(schemas, "LoginRequest", ["email", "password"], "Vietinė paskyra; password tarpai išsaugomi. Pavyzdžio slaptažodis yra sintetinis ir netinka tikram prisijungimui.");
        Strict(schemas, "RefreshRequest", ["refreshToken"], "Paskutinis gautas refresh tokenas. Saugoti kaip slaptą reikšmę; nespausdinti žurnaluose.");
        Strict(schemas, "TwoFactorCodeRequest", ["code"], "6 skaitmenų kodas iš autentifikavimo programėlės.");
        Strict(schemas, "TwoFactorDisableRequest", ["password"], "Slaptažodis ir lygiai vienas iš twoFactorCode / recoveryCode.");
        foreach (var name in new[] { "TwoFactorSetupResponse", "RecoveryCodesResponse" })
        {
            if (schemas[name] is OpenApiSchema response) { response.Required = response.Properties!.Keys.ToHashSet(); }
        }
        if (schemas["ApiProblem"] is OpenApiSchema apiProblem)
        {
            apiProblem.Properties!["twoFactorRequired"] = new OpenApiSchema { Type = JsonSchemaType.Boolean, Description = "true, kai prisijungimui trūksta 2FA kodo arba jis neteisingas." };
        }
        if (schemas["UserResource"].Properties!["twoFactorEnabled"] is OpenApiSchema twoFactorEnabled) { twoFactorEnabled.Description = "Ar paskyrai įjungtas TOTP 2FA."; }
        Strict(schemas, "RoleAssignmentRequest", ["role"], "shelterStaff – su esama shelterId; administrator / caregiver – be shelterId (null arba nenurodyta).");
        if (schemas["RoleAssignmentRequest"].Properties!["role"] is OpenApiSchema assignedRole) { assignedRole.Enum = RoleValues(); }
        if (schemas["UserResource"].Properties!["role"] is OpenApiSchema userRole) { userRole.Enum = RoleValues(); }
        if (schemas["TokenResponse"] is OpenApiSchema token)
        {
            token.Required = token.Properties!.Keys.ToHashSet();
            if (token.Properties["tokenType"] is OpenApiSchema tokenType) { tokenType.Const = "Bearer"; }
            token.Properties["accessToken"].Description = "Pasirašytas HS256 JWT su sub, role, sid, jti, iss, aud, iat, exp. Siunčiamas Authorization: Bearer antraštėje.";
            token.Properties["expiresAt"].Description = "Access JWT galiojimo pabaiga (15 min.).";
            token.Properties["refreshToken"].Description = "Neskaidrus 256 bitų tokenas; serveryje saugomas tik SHA-256 hash.";
            token.Properties["refreshTokenExpiresAt"].Description = "Šio refresh tokeno galiojimo pabaiga (7 d.).";
        }

        foreach (var (path, pathItem) in document.Paths.Where(x => Handles(x.Key)))
        {
            foreach (var (method, operation) in pathItem.Operations!)
            {
                var verb = method.ToString().ToUpperInvariant();
                var spec = Operations[(path, verb)];
                var secured = operation.Security?.Count > 0;
                var instance = path.Replace("{id}", "2", StringComparison.Ordinal);
                operation.OperationId = verb.ToLowerInvariant() + path.Replace("/", "_").Replace("{", "").Replace("}", "");
                operation.Summary = spec.Summary;
                operation.Description = spec.Description;
                foreach (var parameter in (operation.Parameters ?? []).OfType<OpenApiParameter>())
                {
                    (parameter.Description, parameter.Example) = parameter.Name!.ToLowerInvariant() switch
                    {
                        "role" => ("administrator, shelterStaff arba caregiver.", (JsonNode)JsonValue.Create("shelterStaff")),
                        "shelterid" => ("Priskirtos prieglaudos teigiamas ID.", JsonValue.Create(1)),
                        "page" => ("Puslapis nuo 1; numatyta 1. Už ribų → 200, items tuščias.", JsonValue.Create(1)),
                        "pagesize" => ("Puslapio dydis 1–100; numatyta 20.", JsonValue.Create(20)),
                        _ => ("Teigiamas naudotojo int64 ID. Netinkamas skaitinis ID → 400; nesantis → 404.", JsonValue.Create(2))
                    };
                }
                operation.Responses = new OpenApiResponses
                {
                    [spec.Success] = spec.Resource is null
                        ? new OpenApiResponse { Description = path == "/api/auth/logout" ? "Sesija atšaukta; kūnas tuščias, Content-Type nėra." : "2FA išjungtas; kūnas tuščias, Content-Type nėra." }
                        : Response(spec.Resource, Example(spec.Example!), "application/json", "Sėkmė", document)
                };
                var success = (OpenApiResponse)operation.Responses[spec.Success];
                if (spec.Success == "201")
                {
                    success.Headers = new Dictionary<string, IOpenApiHeader>
                    { ["Location"] = new OpenApiHeader { Description = "Naujos paskyros profilio URI (prieinamas prisijungus).", Schema = new OpenApiSchema { Type = JsonSchemaType.String }, Example = JsonValue.Create("/api/auth/me") } };
                }
                if (spec.Resource is "TokenResponse" or "TwoFactorSetupResponse" or "RecoveryCodesResponse")
                {
                    success.Headers = new Dictionary<string, IOpenApiHeader>
                    { ["Cache-Control"] = new OpenApiHeader { Description = "Atsakymai su tokenais / paslaptimis nekešuojami.", Schema = new OpenApiSchema { Type = JsonSchemaType.String }, Example = JsonValue.Create("no-store") } };
                }
                foreach (var code in spec.Errors)
                {
                    var problem = new JsonObject { ["status"] = code, ["title"] = code == 500 ? "Serverio klaida" : "Užklausa neįvykdyta", ["instance"] = instance };
                    // A JWT middleware challenge has no domain detail; rejected credentials explain the cause.
                    if (code != 415 && !(code == 401 && secured)) { problem["detail"] = Detail(path, code); }
                    if (code == 401 && path == "/api/auth/login") { problem["twoFactorRequired"] = true; }
                    operation.Responses[code.ToString()] = Response("ApiProblem", problem, "application/problem+json", Detail(path, code), document);
                    if (code == 429)
                    {
                        ((OpenApiResponse)operation.Responses["429"]).Headers = new Dictionary<string, IOpenApiHeader>
                        { ["Retry-After"] = new OpenApiHeader { Schema = new OpenApiSchema { Type = JsonSchemaType.Integer }, Example = JsonValue.Create(300), Description = "Po kiek sekundžių galima bandyti vėl." } };
                    }
                    if (code == 401)
                    {
                        ((OpenApiResponse)operation.Responses["401"]).Headers = new Dictionary<string, IOpenApiHeader>
                        { ["WWW-Authenticate"] = new OpenApiHeader { Schema = new OpenApiSchema { Type = JsonSchemaType.String }, Example = JsonValue.Create("Bearer"), Description = "Bearer iššūkis." } };
                    }
                }
                if (spec.Request is not null)
                {
                    var example = Example(spec.Request);
                    operation.RequestBody = new OpenApiRequestBody
                    {
                        Required = true,
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/json"] = new() { Schema = new OpenApiSchemaReference(spec.Request, document), Example = example },
                            ["text/json"] = new() { Schema = new OpenApiSchemaReference(spec.Request, document), Example = example.DeepClone() },
                            ["application/*+json"] = new() { Schema = new OpenApiSchemaReference(spec.Request, document), Example = example.DeepClone() }
                        }
                    };
                }
            }
        }
        return Task.CompletedTask;
    }

    private static List<JsonNode> RoleValues() => [JsonValue.Create("administrator"), JsonValue.Create("shelterStaff"), JsonValue.Create("caregiver")];

    private static void Strict(IDictionary<string, IOpenApiSchema> schemas, string name, string[] required, string description)
    {
        if (schemas[name] is not OpenApiSchema schema) { return; }
        schema.AdditionalPropertiesAllowed = false;
        schema.Required = required.ToHashSet();
        schema.Description = description;
        foreach (var field in required)
        {
            if (schema.Properties![field] is OpenApiSchema property && property.Type == JsonSchemaType.String && (property.MinLength ?? 0) < 1)
            { property.MinLength = 1; }
        }
    }

    private static OpenApiResponse Response(string schema, JsonNode? example, string mediaType, string description, OpenApiDocument document) => new()
    {
        Description = description,
        Content = new Dictionary<string, OpenApiMediaType> { [mediaType] = new() { Schema = new OpenApiSchemaReference(schema, document), Example = example } }
    };

    private static string Detail(string path, int code) => (path, code) switch
    {
        ("/api/auth/login", 401) => "Šiai paskyrai reikalingas 2FA kodas (twoFactorCode) arba atsarginis kodas (recoveryCode).",
        (_, 429) => "Per daug neteisingų 2FA bandymų. Bandyti vėliau.",
        ("/api/auth/two-factor/enable", 400) => "Neteisingas 2FA kodas arba netinkamas formatas.",
        ("/api/auth/two-factor/disable", 400) => "Neteisingas slaptažodis arba 2FA kodas, arba nenurodytas lygiai vienas kodas.",
        ("/api/auth/two-factor/disable", 409) => "2FA neįjungtas.",
        ("/api/auth/two-factor/setup" or "/api/auth/two-factor/enable", 409) => "2FA jau įjungtas arba nustatymas nepradėtas.",
        ("/api/auth/refresh", 401) => "Refresh tokenas negalioja, nebegalioja arba jau panaudotas.",
        (_, 400) => "Netinkama įvestis: privalomi laukai, formatas, ilgis, nenumatyti laukai arba rolės / prieglaudos derinys.",
        (_, 401) => "Reikalingas galiojantis prisijungimas: nėra tokeno, jis suklastotas, pasibaigęs arba sesija atšaukta.",
        (_, 403) => "Veiksmas su šiuo ištekliumi neleidžiamas.",
        (_, 404) => "Išteklius nerastas nurodytoje apimtyje.",
        ("/api/auth/register", 409) => "Paskyra su šiuo el. pašto adresu jau yra.",
        (_, 409) => "Administratorius negali keisti savo rolės arba veiksmas pažeistų duomenų ryšį.",
        (_, 415) => "Kūnui reikalingas palaikomas JSON media tipas.",
        (_, 500) => "Užklausos apdoroti nepavyko. Netikėtas serverio sutrikimas; pasiruoštuose scenarijuose laikomas nesėkme.",
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };

    private static JsonNode Example(string name) => JsonNode.Parse(name switch
    {
        "RegisterRequest" => """{"name":"Rasa Globėja","email":"rasa@example.test","password":"synthetic-example-only"}""",
        "LoginRequest" => """{"email":"admin@example.test","password":"synthetic-example-only"}""",
        "RefreshRequest" => """{"refreshToken":"synthetic-refresh-token-example"}""",
        "RoleAssignmentRequest" => """{"role":"shelterStaff","shelterId":1}""",
        "TwoFactorCodeRequest" => """{"code":"123456"}""",
        "TwoFactorDisableRequest" => """{"password":"synthetic-example-only","twoFactorCode":"123456"}""",
        "setup" => """{"secret":"JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP","otpauthUri":"otpauth://totp/Laikina%20letena:rasa%40example.test?secret=JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP&issuer=Laikina%20letena&algorithm=SHA1&digits=6&period=30","algorithm":"SHA1","digits":6,"period":30}""",
        "recovery" => """{"recoveryCodes":["ABCDE-FGH23","JKLMN-PQR45","STUVW-XYZ67","AB2CD-EF3GH","JK4LM-NP5QR","ST6UV-WX7YZ","A2B3C-D4E5F","G6H7J-K2L3M","N4P5Q-R6S7T","U2V3W-X4Y5Z"]}""",
        "tokens" => """{"accessToken":"synthetic.jwt.example","tokenType":"Bearer","expiresAt":"2026-12-17T12:15:00Z","refreshToken":"synthetic-refresh-token-example","refreshTokenExpiresAt":"2026-12-24T12:00:00Z"}""",
        "me" => """{"id":6,"name":"Rasa Globėja","email":"rasa@example.test","role":"caregiver","shelterId":null,"twoFactorEnabled":false,"createdAt":"2026-12-17T12:00:00Z","updatedAt":"2026-12-17T12:00:00Z","links":{"self":"/api/auth/me"}}""",
        "user" => """{"id":2,"name":"Kauno darbuotojas","email":"kaunas@example.test","role":"shelterStaff","shelterId":1,"twoFactorEnabled":false,"createdAt":"2026-12-17T12:00:00Z","updatedAt":"2026-12-17T12:00:00Z","links":{"role":"/api/users/2/role","shelter":"/api/shelters/1"}}""",
        "users" => """{"items":[{"id":2,"name":"Kauno darbuotojas","email":"kaunas@example.test","role":"shelterStaff","shelterId":1,"twoFactorEnabled":false,"createdAt":"2026-12-17T12:00:00Z","updatedAt":"2026-12-17T12:00:00Z","links":{"role":"/api/users/2/role","shelter":"/api/shelters/1"}}],"page":1,"pageSize":20,"totalCount":1,"totalPages":1,"links":{"self":"/api/users?role=shelterStaff&page=1&pageSize=20","first":"/api/users?role=shelterStaff&page=1&pageSize=20","last":"/api/users?role=shelterStaff&page=1&pageSize=20"}}""",
        _ => throw new InvalidOperationException(name)
    })!;
}
