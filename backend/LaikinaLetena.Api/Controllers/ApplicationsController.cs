using System.Text.Json;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaikinaLetena.Api.Controllers;

[ApiController, Authorize, Route("api/foster-applications")]
// Paraisku skaitymui ir keitimui visada reikia prisijungimo.
public sealed class ApplicationsController(ApplicationService applications) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<ApplicationResource>> List([FromQuery] ApplicationQuery query, CancellationToken ct) => applications.ListAsync(query, Request, ct);

    [HttpGet("/api/shelters/{shelterId:long}/animals/{animalId:long}/foster-applications")]
    public Task<PageResult<ApplicationResource>> NestedList(long shelterId, long animalId, [FromQuery] ApplicationQuery query, CancellationToken ct) =>
        applications.ListAsync(query, Request, ct, shelterId, animalId);

    [HttpGet("{id:long}")]
    public Task<ApplicationResource> Get(long id, CancellationToken ct) => applications.GetAsync(id, ct);

    [HttpGet("/api/shelters/{shelterId:long}/animals/{animalId:long}/foster-applications/{id:long}")]
    // Pilna grandine viename URL: prieglauda -> gyvunas -> konkreti paraiska.
    // Vien egzistuojanciu ID nepakanka: jie turi priklausyti tai paciai grandinei.
    public Task<ApplicationResource> NestedGet(long shelterId, long animalId, long id, CancellationToken ct) => applications.GetAsync(id, ct, shelterId, animalId);

    [HttpPost]
    [ProducesResponseType<ApplicationResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(ApplicationCreateRequest request, CancellationToken ct)
    {
        var resource = await applications.CreateAsync(request, ct);
        return Created($"/api/foster-applications/{resource.Id}", resource);
    }

    [HttpPatch("{id:long}")]
    public Task<ApplicationResource> Patch(long id, JsonElement patch, CancellationToken ct) => applications.PatchAsync(id, patch, ct);

    [HttpPatch("{id:long}/status")]
    // Sprendimas atskirtas nuo paprasto PATCH, kad globejas pats nepatvirtintu savo paraiskos.
    public Task<ApplicationResource> Decide(long id, DecisionRequest request, CancellationToken ct) => applications.DecideAsync(id, request, ct);

    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await applications.DeleteAsync(id, ct);
        return NoContent();
    }
}
