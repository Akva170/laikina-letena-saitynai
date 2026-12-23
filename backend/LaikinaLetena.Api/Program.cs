using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args.Where(x => x is not ("--inspect-db" or "--initialize-db")).ToArray());
// Programos pradzia: cia sujungiami DB, servisai, prisijungimas ir HTTP marsrutai.
if (args.Contains("--inspect-db") || args.Contains("--initialize-db"))
{
    try { return await DatabaseCommands.RunAsync(builder.Configuration, args.Contains("--initialize-db")); }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"DB command failed: {exception.GetType().Name}. Slaptos reikšmės nerodomos.");
        return 1;
    }
}
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("ShelterDatabase")))
{
    // Outside Development there is no local default: the hosted app must receive its connection string from configuration.
    throw new InvalidOperationException("ConnectionStrings:ShelterDatabase nenurodytas; ne Development aplinkoje jis privalomas.");
}
// Read lazily so host-level configuration overrides (tests) apply.
builder.Services.AddDbContext<ShelterDbContext>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("ShelterDatabase") ?? "Host=localhost;Database=laikina_letena;Username=laikina_letena_app",
    postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "lab1")));
// App Service terminates TLS at its front end and forwards the original scheme / client address.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentActor>();
builder.Services.AddScoped<ShelterService>();
// AddScoped duoda atskira serviso egzemplioriu kiekvienai HTTP uzklausai.
builder.Services.AddScoped<AnimalService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<TwoFactorService>();
// Encrypts stored TOTP secrets. Keys: local user profile in development; on App Service the shared, persistent %HOME% storage.
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("LaikinaLetena.Api");
if (Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID") is not null && Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } home)
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(home, "ASP.NET", "DataProtection-Keys")));
}
builder.Services.AddSingleton<TokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<TokenService>((options, tokens) =>
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = tokens.Key,
            ValidateIssuer = true,
            ValidIssuer = TokenService.Issuer,
            ValidateAudience = true,
            ValidAudience = TokenService.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "sub",
            RoleClaimType = "role",
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
        options.Events = new JwtBearerEvents
        {
            // Signature, issuer, audience and lifetime are already valid here; the server-side session decides revocation.
            OnTokenValidated = async context =>
            {
                var principal = context.Principal!;
                if (!Guid.TryParse(principal.FindFirst(TokenService.SessionClaim)?.Value, out var sessionId) ||
                    !long.TryParse(principal.FindFirst("sub")?.Value, out var actorId) ||
                    !await context.HttpContext.RequestServices.GetRequiredService<AuthService>()
                        .IsSessionActiveAsync(sessionId, actorId, context.HttpContext.RequestAborted))
                {
                    context.Fail("Session is not active.");
                }
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddPolicy("Client", policy =>
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? (builder.Environment.IsDevelopment()
            ? ["http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:4173", "http://127.0.0.1:4173"]
            : []);
    if (origins.Length > 0)
    {
        policy.WithOrigins(origins).WithMethods("GET", "POST", "PATCH", "DELETE")
            .WithHeaders("Content-Type", "Authorization").WithExposedHeaders("Location");
    }
}));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
{
    // Specifikacija sudaroma is tikru marsrutu ir DTO, o transformeriai prideda kodus bei pavyzdzius.
    options.AddDocumentTransformer<Lab1OpenApiTransformer>();
    options.AddDocumentTransformer<AuthOpenApiTransformer>();
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info.Title = "Laikina letena API";
        document.Info.Version = "v1";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Įvesti accessToken iš POST /api/auth/login arba /api/auth/refresh atsakymo, be Bearer priešdėlio. Po logout tos sesijos tokenas atmetamas."
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, ct) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security = [new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            }];
        }
        return Task.CompletedTask;
    });
});
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
var app = builder.Build();
// Fail fast when the signing secret is missing or weak instead of failing at the first login.
app.Services.GetRequiredService<TokenService>();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages(async context =>
    await Results.Problem(statusCode: context.HttpContext.Response.StatusCode,
        title: "Užklausa neįvykdyta", instance: context.HttpContext.Request.Path).ExecuteAsync(context.HttpContext));
// Published React files share the API origin. API and missing asset routes must keep their HTTP errors.
var hasClient = Directory.Exists(app.Environment.WebRootPath);
if (hasClient)
{
    app.UseDefaultFiles();
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = context =>
        {
            context.Context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Context.Response.Headers["Referrer-Policy"] = "no-referrer";
            if (context.File.Name == "index.html")
            {
                context.Context.Response.Headers.CacheControl = "no-cache";
            }
        }
    });
}
app.UseRouting();
// Uzklausa pereina per siuos sluoksnius pries pasiekdama controller metoda.
app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/health/ready", async (ShelterDbContext db, CancellationToken ct) =>
{
    try
    {
        return await db.Database.CanConnectAsync(ct) && !(await db.Database.GetPendingMigrationsAsync(ct)).Any()
            ? Results.Ok(new { status = "ready" })
            : Results.Problem(statusCode: 503, title: "Duomenų bazė neparengta");
    }
    catch { return Results.Problem(statusCode: 503, title: "Duomenų bazė neparengta"); }
});
app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Laikina letena API v1");
    options.DocumentTitle = "Laikina letena – API";
    options.ConfigObject.PersistAuthorization = false;
    options.ConfigObject.ValidatorUrl = null;
});
app.MapControllers();
// Be sio kvietimo controller atributuose aprasyti API adresai nebutu pasiekiami.

if (hasClient)
{
    // Restrict SPA fallback to client routes so /api/*, /assets/* and /health/* never return HTML.
    foreach (var route in new[] { "/", "/animals/{*path:nonfile}", "/shelters/{*path:nonfile}",
        "/applications/{*path:nonfile}", "/login", "/register", "/account", "/users" })
    {
        app.MapFallbackToFile(route, "index.html").ExcludeFromDescription();
    }
}

app.Run();
return 0;

public partial class Program;
