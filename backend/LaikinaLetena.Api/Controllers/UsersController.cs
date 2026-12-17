using LaikinaLetena.Api.Contracts;
using LaikinaLetena.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaikinaLetena.Api.Controllers;

[ApiController, Authorize, Route("api/users")]
public sealed class UsersController(UserService users) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<UserResource>> List([FromQuery] UserQuery query, CancellationToken ct) => users.ListAsync(query, Request, ct);

    [HttpPatch("{id:long}/role")]
    public Task<UserResource> AssignRole(long id, RoleAssignmentRequest request, CancellationToken ct) => users.AssignRoleAsync(id, request, ct);
}
