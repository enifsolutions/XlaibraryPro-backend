using MediatR;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Application.Features.AI.Queries.GetDashboardInsights;
using XlibraryPro.Application.Features.Reports.DTOs;
using XlibraryPro.Application.Features.Reports.Queries;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController(IMediator mediator) : ControllerBase
{
    // GET api/dashboard/stats (the reports page uses these figures too)
    [HttpGet("stats")]
    [ProducesResponseType(typeof(LibrarySummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Stats(CancellationToken ct)
        => Ok(await mediator.Send(new GetLibrarySummaryQuery(), ct));

    // GET api/dashboard/recent-loans
    [HttpGet("recent-loans")]
    [ProducesResponseType(typeof(IEnumerable<DashboardLoanDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RecentLoans(CancellationToken ct)
        => Ok(await mediator.Send(new GetRecentLoansQuery(), ct));

    // GET api/dashboard/overdue
    [HttpGet("overdue")]
    [ProducesResponseType(typeof(IEnumerable<DashboardLoanDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Overdue(CancellationToken ct)
        => Ok(await mediator.Send(new GetOverdueNowQuery(), ct));

    // GET api/dashboard/insights
    [HttpGet("insights")]
    [ProducesResponseType(typeof(Insights), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInsights(CancellationToken ct)
        => Ok(await mediator.Send(new GetDashboardInsightsQuery(), ct));
}
