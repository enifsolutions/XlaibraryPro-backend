using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Common.Security;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using XlibraryPro.Application.Features.Settings.Commands.ActionClosedDay;
using XlibraryPro.Application.Features.Settings.Commands.ActionLoanSetting;
using XlibraryPro.Application.Features.Settings.DTOs;
using XlibraryPro.Application.Features.Settings.Queries;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController(IMediator mediator) : ControllerBase
{
    // GET api/settings/loan
    [HttpGet("loan")]
    [ProducesResponseType(typeof(LoanSettingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLoanSettings(CancellationToken ct)
    {
        var result = await mediator.Send(new GetLoanSettingQuery(), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // PUT api/settings/loan
    [HttpPut("loan")]
    [Authorize(Policy = Permissions.ManageStaff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateLoanSettings([FromBody] ActionLoanSettingCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { VAction = "UPDATE" }, ct);
        return result.Succeeded ? NoContent() : Failure(result.Errors);
    }

    // GET api/settings/closed-days
    [HttpGet("closed-days")]
    [ProducesResponseType(typeof(IEnumerable<ClosedDayDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClosedDays(CancellationToken ct)
        => Ok(await mediator.Send(new GetClosedDaysQuery(), ct));

    // GET api/settings/closed-days/123
    [HttpGet("closed-days/{id:long}")]
    [ProducesResponseType(typeof(ClosedDayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetClosedDay(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetClosedDayByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // POST api/settings/closed-days
    [HttpPost("closed-days")]
    [Authorize(Policy = Permissions.ManageStaff)]
    [ProducesResponseType(typeof(long), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateClosedDay([FromBody] ActionClosedDayCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = 0, VAction = "ADD" }, ct);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetClosedDay), new { id = result.CloseDayId }, result.CloseDayId)
            : Failure(result.Errors);
    }

    // PUT api/settings/closed-days/123
    [HttpPut("closed-days/{id:long}")]
    [Authorize(Policy = Permissions.ManageStaff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateClosedDay(long id, [FromBody] ActionClosedDayCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = id, VAction = "UPDATE" }, ct);
        return result.Succeeded ? NoContent() : Failure(result.Errors);
    }

    // DELETE api/settings/closed-days/123 (the row is kept and marked inactive)
    [HttpDelete("closed-days/{id:long}")]
    [Authorize(Policy = Permissions.ManageStaff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteClosedDay(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new ActionClosedDayCommand { Id = id, VAction = "DELETE" }, ct);
        return result.Succeeded ? NoContent() : Failure(result.Errors);
    }

    private IActionResult Failure(IDictionary<string, string[]>? errors)
    {
        if (errors is null)
            return BadRequest(new { success = false });

        var state = new ModelStateDictionary();
        foreach (var (field, messages) in errors)
            foreach (var message in messages)
                state.AddModelError(field, message);

        return ValidationProblem(state);
    }
}
