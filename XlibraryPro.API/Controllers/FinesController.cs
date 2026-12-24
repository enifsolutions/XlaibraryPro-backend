using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Common.Security;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using XlibraryPro.Application.Features.Fines.Commands.ActionFine;
using XlibraryPro.Application.Features.Fines.DTOs;
using XlibraryPro.Application.Features.Fines.Queries;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FinesController(IMediator mediator) : ControllerBase
{
    // GET api/fines
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FineDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await mediator.Send(new GetAllFinesQuery(), ct));

    // GET api/fines/123
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(FineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetFineByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // GET api/fines/loan/123
    [HttpGet("loan/{loanId:long}")]
    [ProducesResponseType(typeof(FineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByLoan(long loanId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetFineByLoanQuery(loanId), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // POST api/fines/123/pay  { "notes": "cash" }
    [HttpPost("{id:long}/pay")]
    [ProducesResponseType(typeof(FineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Pay(long id, [FromBody] ActionFineCommand cmd, CancellationToken ct)
        => ActAsync(new ActionFineCommand { Id = id, Notes = cmd.Notes, VAction = "PAY" }, ct);

    // POST api/fines/123/waive  { "reason": "first offence" }
    [HttpPost("{id:long}/waive")]
    [Authorize(Policy = Permissions.WaiveFines)]
    [ProducesResponseType(typeof(FineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Waive(long id, [FromBody] ActionFineCommand cmd, CancellationToken ct)
        => ActAsync(new ActionFineCommand { Id = id, Reason = cmd.Reason, VAction = "WAIVE" }, ct);

    private async Task<IActionResult> ActAsync(ActionFineCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd, ct);
        if (result.Succeeded)
            return await GetById(result.FineId, ct);
        if (result.Errors is null)
            return BadRequest(new { success = false });

        var state = new ModelStateDictionary();
        foreach (var (field, messages) in result.Errors)
            foreach (var message in messages)
                state.AddModelError(field, message);

        return ValidationProblem(state);
    }
}
