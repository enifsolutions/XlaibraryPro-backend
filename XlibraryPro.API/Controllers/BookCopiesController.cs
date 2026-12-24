using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Common.Security;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using XlibraryPro.Application.Features.BookCopies.Commands.ActionBookCopy;
using XlibraryPro.Application.Features.BookCopies.DTOs;
using XlibraryPro.Application.Features.BookCopies.Queries;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/book-copies")]
public class BookCopiesController(IMediator mediator) : ControllerBase
{
    // GET api/book-copies
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<BookCopyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await mediator.Send(new GetAllBookCopiesQuery(), ct));

    // GET api/books/123/copies
    [HttpGet("~/api/books/{bookId:long}/copies")]
    [ProducesResponseType(typeof(IEnumerable<BookCopyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByBook(long bookId, CancellationToken ct)
        => Ok(await mediator.Send(new GetCopiesByBookQuery(bookId), ct));

    // GET api/book-copies/123
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(BookCopyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetBookCopyByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // GET api/book-copies/barcode?barcode=BC001 (a query value, so that any barcode can be looked up)
    [HttpGet("barcode")]
    [ProducesResponseType(typeof(BookCopyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByBarcode([FromQuery] string? barcode, CancellationToken ct)
    {
        var result = await mediator.Send(new GetBookCopyByBarcodeQuery(barcode), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // POST api/book-copies
    [HttpPost]
    [Authorize(Policy = Permissions.ManageBooks)]
    [ProducesResponseType(typeof(long), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] ActionBookCopyCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = 0, VAction = "ADD" }, ct);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetById), new { id = result.BookCopiesId }, result.BookCopiesId)
            : Failure(result);
    }

    // PUT api/book-copies/123
    [HttpPut("{id:long}")]
    [Authorize(Policy = Permissions.ManageBooks)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(long id, [FromBody] ActionBookCopyCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd with { Id = id, VAction = "UPDATE" }, ct);
        return result.Succeeded ? NoContent() : Failure(result);
    }

    // DELETE api/book-copies/123 (the row is kept and marked inactive)
    [HttpDelete("{id:long}")]
    [Authorize(Policy = Permissions.ManageBooks)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var result = await mediator.Send(new ActionBookCopyCommand { Id = id, VAction = "DELETE" }, ct);
        return result.Succeeded ? NoContent() : Failure(result);
    }

    private IActionResult Failure(ActionBookCopyResult result)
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
