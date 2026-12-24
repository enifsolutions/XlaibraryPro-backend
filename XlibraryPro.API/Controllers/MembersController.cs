using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Common.Security;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using XlibraryPro.Application.Features.Members.Commands.ActionMember;
using XlibraryPro.Application.Features.Members.DTOs;
using XlibraryPro.Application.Features.Members.Queries.GetAllMembers;
using XlibraryPro.Application.Features.Members.Queries.GetMemberById;
using XlibraryPro.Application.Features.Members.Queries.SearchMembers;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembersController(IMediator mediator) : ControllerBase
{
    // GET api/members
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MemberDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await mediator.Send(new GetAllMembersQuery(), ct));

    // GET api/members/123
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMemberByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // GET api/members/search?term=perera
    [HttpGet("search")]
    [ProducesResponseType(typeof(IEnumerable<MemberDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string? term, CancellationToken ct)
        => Ok(await mediator.Send(new SearchMembersQuery(term), ct));

    // POST api/members
    [HttpPost]
    [Authorize(Policy = Permissions.ManageMembers)]
    [ProducesResponseType(typeof(long), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] ActionMemberCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = 0, VAction = "ADD" }, ct);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetById), new { id = result.EntranceId }, result.EntranceId)
            : Failure(result);
    }

    // PUT api/members/123
    [HttpPut("{id:long}")]
    [Authorize(Policy = Permissions.ManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(long id, [FromBody] ActionMemberCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = id, VAction = "UPDATE" }, ct);
        return result.Succeeded ? NoContent() : Failure(result);
    }

    private IActionResult Failure(ActionMemberResult result)
    {
        if (result.Errors is null)
            return BadRequest(new { success = false });

        var state = new ModelStateDictionary();
        foreach (var (field, messages) in result.Errors)
            foreach (var message in messages)
                state.AddModelError(field, message);

        return ValidationProblem(state);
    }
}
