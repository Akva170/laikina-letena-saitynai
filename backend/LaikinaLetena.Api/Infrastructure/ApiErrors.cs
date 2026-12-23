using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaikinaLetena.Api.Infrastructure;

public sealed class ApiException(int status, string message, IReadOnlyDictionary<string, object?>? extensions = null,
    int? retryAfterSeconds = null) : Exception(message)
{
    public int Status { get; } = status;
    public IReadOnlyDictionary<string, object?> Extensions { get; } = extensions ?? new Dictionary<string, object?>();
    public int? RetryAfterSeconds { get; } = retryAfterSeconds;
    public static ApiException Missing() => new(404, "Išteklius nerastas nurodytoje apimtyje.");
    public static ApiException Invalid(string message) => new(400, message);
    public static ApiException Conflict(string message) => new(409, message);
    public static ApiException Forbidden() => new(403, "Veiksmas su šiuo ištekliumi neleidžiamas.");
    public static ApiException Unauthorized() => new(401, "Reikalingas galiojantis prisijungimas.");
}

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    // Zinomos ivesties, teisiu ir rysiu klaidos paverciamos prasmingais HTTP atsakymais.
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken ct)
    {
        var postgres = error is DbUpdateException update ? update.InnerException as PostgresException : error as PostgresException;
        var knownConflict = postgres?.SqlState is PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.CheckViolation;
        var status = error is ApiException api ? api.Status : knownConflict ? 409 : 500;
        // Nenumatyta klaida lieka 500 ir registruojama; jos neslepiame po tariamu 200 ar 400.
        var detail = error is ApiException expected ? expected.Message : knownConflict
            ? "Veiksmas pažeistų duomenų ryšį arba būsenos apribojimą."
            : "Užklausos apdoroti nepavyko.";
        if (status == 500) { logger.LogError("Request failed with {ExceptionType}", error.GetType().Name); }
        context.Response.StatusCode = status;
        // RFC 9110: every 401 names the authentication scheme, including rejected login / refresh credentials.
        if (status == 401) { context.Response.Headers.WWWAuthenticate = "Bearer"; }
        if (error is ApiException { RetryAfterSeconds: int retryAfter })
        {
            context.Response.Headers.RetryAfter = retryAfter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status == 500 ? "Serverio klaida" : "Užklausa neįvykdyta",
            Detail = detail,
            Instance = context.Request.Path
        };
        foreach (var (key, value) in (error as ApiException)?.Extensions ?? new Dictionary<string, object?>()) { problem.Extensions[key] = value; }
        await context.Response.WriteAsJsonAsync(problem, options: (System.Text.Json.JsonSerializerOptions?)null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
