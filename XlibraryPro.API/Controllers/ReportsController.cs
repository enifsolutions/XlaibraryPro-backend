using MediatR;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Features.Reports.DTOs;
using XlibraryPro.Application.Features.Reports.Queries;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController(IMediator mediator) : ControllerBase
{
    // GET api/reports/monthly
    [HttpGet("monthly")]
    [ProducesResponseType(typeof(IEnumerable<MonthlyActivityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Monthly(CancellationToken ct)
        => Ok(await mediator.Send(new GetMonthlyActivityQuery(), ct));

    // GET api/reports/books-by-type
    [HttpGet("books-by-type")]
    [ProducesResponseType(typeof(IEnumerable<BookTypeCountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BooksByType(CancellationToken ct)
        => Ok(await mediator.Send(new GetBooksByTypeQuery(), ct));

    // GET api/reports/top-books
    [HttpGet("top-books")]
    [ProducesResponseType(typeof(IEnumerable<TopBookDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TopBooks(CancellationToken ct)
        => Ok(await mediator.Send(new GetTopBooksQuery(), ct));
}
