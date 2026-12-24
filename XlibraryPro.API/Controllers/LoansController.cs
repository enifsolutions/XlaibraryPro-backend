using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using XlibraryPro.Application.Features.Loans.Commands.ActionLoan;
using XlibraryPro.Application.Features.Loans.DTOs;
using XlibraryPro.Application.Features.Loans.Queries;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoansController(IMediator mediator) : ControllerBase
{
    // GET api/loans
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<LoanDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await mediator.Send(new GetAllLoansQuery(), ct));

    // GET api/loans/overdue
    [HttpGet("overdue")]
    [ProducesResponseType(typeof(IEnumerable<LoanDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverdue(CancellationToken ct)
        => Ok(await mediator.Send(new GetOverdueLoansQuery(), ct));

    // GET api/loans/123
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(LoanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetLoanByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // GET api/loans/borrower/123
    [HttpGet("borrower/{entranceId:long}")]
    [ProducesResponseType(typeof(BorrowerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBorrower(long entranceId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetBorrowerQuery(entranceId), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // GET api/loans/due-date
    [HttpGet("due-date")]
    [ProducesResponseType(typeof(NewDueDateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNewDueDate(CancellationToken ct)
    {
        var result = await mediator.Send(new GetNewDueDateQuery(), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // POST api/loans
    [HttpPost]
    [ProducesResponseType(typeof(long), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Issue([FromBody] ActionLoanCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = 0, VAction = "ISSUE" }, ct);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetById), new { id = result.LoanId }, result.LoanId)
            : Failure(result);
    }

    // POST api/loans/123/return
    [HttpPost("{id:long}/return")]
    [ProducesResponseType(typeof(LoanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Return(long id, CancellationToken ct)
        // An ID of 0 would mean "by barcode" to the command.
        => id > 0
            ? ActAsync(new ActionLoanCommand { Id = id, VAction = "RETURN" }, ct)
            : Task.FromResult<IActionResult>(NotFound());

    // POST api/loans/return  { "barcode": "BC001" }
    [HttpPost("return")]
    [ProducesResponseType(typeof(LoanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> ReturnByBarcode([FromBody] ActionLoanCommand cmd, CancellationToken ct)
        => ActAsync(new ActionLoanCommand { Barcode = cmd.Barcode, VAction = "RETURN" }, ct);

    // POST api/loans/123/renew
    [HttpPost("{id:long}/renew")]
    [ProducesResponseType(typeof(LoanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Renew(long id, CancellationToken ct)
        => ActAsync(new ActionLoanCommand { Id = id, VAction = "RENEW" }, ct);

    private async Task<IActionResult> ActAsync(ActionLoanCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd, ct);
        return result.Succeeded ? await GetById(result.LoanId, ct) : Failure(result);
    }

    private IActionResult Failure(ActionLoanResult result)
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
