using BidaPlatform.Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BidaPlatform.Application.UseCases.AI.GetVenueInsights;
using BidaPlatform.Application.UseCases.AI.GetAiAnalysisHistory;

namespace BidaPlatform.Presentation.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize(Roles = "SuperAdmin,Manager")]
public class AiController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserContext _currentUser;

    public AiController(IMediator mediator, ICurrentUserContext currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet("venues/{venueId:guid}/insights")]
    public async Task<IActionResult> GetVenueInsights(Guid venueId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        var result = await _mediator.Send(new GetVenueInsightsQuery(_currentUser.UserId, venueId, fromDate, toDate));
        return Ok(result);
    }

    [HttpGet("venues/{venueId:guid}/history")]
    public async Task<IActionResult> GetVenueAiHistory(Guid venueId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        var result = await _mediator.Send(new GetAiAnalysisHistoryQuery(_currentUser.UserId, venueId, fromDate, toDate));
        return Ok(result);
    }
}
