using LaikinaLetena.Api.Infrastructure;
using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args.Where(x => x is not ("--inspect-db" or "--initialize-db")).ToArray());
if (args.Contains("--inspect-db") || args.Contains("--initialize-db"))
{
    try { return await DatabaseCommands.RunAsync(builder.Configuration, args.Contains("--initialize-db")); }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"DB command failed: {exception.GetType().Name}. Slaptos reikšmės nerodomos.");
        return 1;
    }
}
if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Tarpinė LAB 1 versija leidžiama tik Development režimu.");
}
builder.Services.AddDbContext<ShelterDbContext>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("ShelterDatabase") ?? "Host=localhost;Database=laikina_letena;Username=laikina_letena_app",
    postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "lab1")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentActor>();
builder.Services.AddScoped<ShelterService>();
builder.Services.AddScoped<AnimalService>();
builder.Services.AddScoped<ApplicationService>();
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
    });
builder.Services.AddAuthorization();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(async context =>
    await Results.Problem(statusCode: context.HttpContext.Response.StatusCode,
        title: "Užklausa neįvykdyta", instance: context.HttpContext.Request.Path).ExecuteAsync(context.HttpContext));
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
app.MapControllers();

app.Run();
return 0;

public partial class Program;
