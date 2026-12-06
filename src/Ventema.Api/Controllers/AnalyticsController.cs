using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ventema.Application.Features.Analytics;

namespace Ventema.Api.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/analytics")]
public class AnalyticsController(IMediator mediator) : ControllerBase
{
    [HttpGet("seasons/{seasonId:guid}")]
    [ProducesResponseType(typeof(SeasonAnalyticsDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonAnalyticsDashboardDto>> GetSeasonAnalytics(
        Guid seasonId,
        [FromQuery] decimal familyDailyWage = 50m,
        CancellationToken cancellationToken = default)
    {
        var dto = await mediator.Send(new GetSeasonAnalyticsQuery(seasonId, familyDailyWage), cancellationToken);
        return Ok(dto);
    }

    [HttpGet("trends")]
    [ProducesResponseType(typeof(MultiSeasonTrendsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MultiSeasonTrendsDto>> GetTrends(
        [FromQuery] Guid? fieldId = null,
        CancellationToken cancellationToken = default)
    {
        var dto = await mediator.Send(new GetMultiSeasonTrendsQuery(fieldId), cancellationToken);
        return Ok(dto);
    }

    [HttpGet("seasons/{seasonId:guid}/fields/{fieldId:guid}/settlement")]
    [ProducesResponseType(typeof(FieldSettlementReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldSettlementReportDto>> GetSettlement(
        Guid seasonId,
        Guid fieldId,
        CancellationToken cancellationToken)
    {
        var dto = await mediator.Send(new GetFieldSettlementReportQuery(seasonId, fieldId), cancellationToken);
        return Ok(dto);
    }
}
