using System.Globalization;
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
    public const string TotalHeader = "X-Total-Count";

    // GET api/loans?status=active|overdue|returned&search=&page=1&pageSize=20
    // A plain array of one page; how many match in all is in the X-Total-Count header.
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<LoanDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        CancellationToken ct, [FromQuery] string? status = null, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = GetLoansQuery.DefaultPageSize)
    {
        var wanted = string.IsNullOrWhiteSpace(status) ? null : status.Trim().ToLowerInvariant();
        if (wanted is not (null or "active" or "overdue" or "returned"))
            return BadRequest(new { error = "Unknown status." });
        return await PageAsync(new GetLoansQuery(wanted, search, page, pageSize), ct);
    }

    // GET api/loans/overdue?search=&page=1&pageSize=20  (with the members' phone numbers)
    [HttpGet("overdue")]
    [ProducesResponseType(typeof(IEnumerable<LoanDto>), StatusCodes.Status200OK)]
    public Task<IActionResult> GetOverdue(
        CancellationToken ct, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = GetLoansQuery.DefaultPageSize)
        => PageAsync(new GetLoansQuery("overdue", search, page, pageSize, IncludePhone: true), ct);

    // GET api/loans/summary
    [HttpGet("summary")]
    [ProducesResponseType(typeof(LoanSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
        => Ok(await mediator.Send(new GetLoanSummaryQuery(), ct));

    private async Task<IActionResult> PageAsync(GetLoansQuery query, CancellationToken ct)
    {
        var result = await mediator.Send(query, ct);
        // No response exists when a test calls the action directly.
        if (HttpContext is not null)
            Response.Headers[TotalHeader] = result.Total.ToString(CultureInfo.InvariantCulture);
        return Ok(result.Items);
    }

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
