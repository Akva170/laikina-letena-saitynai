using System.Text.Json;
using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaikinaLetena.Api.Controllers;

[ApiController, Route("api/animals")]
// Gyvunu CRUD naudoja ta pati controller -> service principa kaip prieglaudos.
public sealed class AnimalsController(AnimalService animals) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<AnimalResource>> List([FromQuery] AnimalQuery query, CancellationToken ct) => animals.ListAsync(query, Request, ct);

    [HttpGet("/api/shelters/{shelterId:long}/animals")]
    // shelterId riboja sarasa iki vienos prieglaudos. Priklausomybe tikrina servisas.
    public Task<PageResult<AnimalResource>> Nested(long shelterId, [FromQuery] AnimalQuery query, CancellationToken ct) => animals.ListAsync(query, Request, ct, shelterId);

    [HttpGet("{id:long}")]
    public Task<AnimalResource> Get(long id, CancellationToken ct) => animals.GetAsync(id, ct);

    [Authorize, HttpPost]
    [ProducesResponseType<AnimalResource>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(AnimalRequest request, CancellationToken ct)
    {
        var resource = await animals.CreateAsync(request, ct);
        return Created($"/api/animals/{resource.Id}", resource);
    }

    [Authorize, HttpPatch("{id:long}")]
    public Task<AnimalResource> Patch(long id, JsonElement patch, CancellationToken ct) => animals.PatchAsync(id, patch, ct);

    [Authorize, HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await animals.DeleteAsync(id, ct);
        return NoContent();
    }
}
