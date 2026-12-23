using System.Text.Json;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaikinaLetena.Api.Controllers;

[ApiController, Route("api/shelters")]
// HTTP dalis: List ir Get skaito, Create sukuria, Patch redaguoja, Delete salina.
// Duomenu ir teisiu taisykles yra ShelterService, o ne siame controller.
public sealed class SheltersController(ShelterService shelters) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<ShelterResource>> List([FromQuery] ShelterQuery query, CancellationToken ct) => shelters.ListAsync(query, Request, ct);

    [HttpGet("{id:long}")]
    public Task<ShelterResource> Get(long id, CancellationToken ct) => shelters.GetAsync(id, ct);

    [Authorize, HttpPost]
    [ProducesResponseType<ShelterResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(ShelterRequest request, CancellationToken ct)
    {
        var resource = await shelters.CreateAsync(request, ct);
        // Sukurus grazinamas 201, naujas objektas ir jo adresas Location antrasteje.
        return Created($"/api/shelters/{resource.Id}", resource);
    }

    [Authorize, HttpPatch("{id:long}")]
    public Task<ShelterResource> Patch(long id, JsonElement patch, CancellationToken ct) => shelters.PatchAsync(id, patch, ct);

    [Authorize, HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await shelters.DeleteAsync(id, ct);
        // 204 reiskia sekminga salinima be atsakymo kuno.
        return NoContent();
    }
}
