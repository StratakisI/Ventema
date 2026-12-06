using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ventema.Application.Features.Care;
using Ventema.Application.Features.Sales;
using Ventema.Application.Features.Water;

namespace Ventema.Api.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/seasons/{seasonId:guid}")]
public class SeasonOperationsController(IMediator mediator) : ControllerBase
{
    // --- Field Care & Soil / Spray / Pruning Expenses ---

    [HttpGet("care-logs")]
    [ProducesResponseType(typeof(SeasonCareOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonCareOverviewDto>> GetCareLogs(
        Guid seasonId,
        [FromQuery] Guid? fieldId = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(new GetSeasonCareLogsQuery(seasonId, fieldId), cancellationToken);
        return Ok(overview);
    }

    [HttpPost("care-logs")]
    [ProducesResponseType(typeof(FieldCareLogDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<FieldCareLogDto>> CreateCareLog(
        Guid seasonId,
        [FromBody] UpsertFieldCareLogPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateFieldCareLogCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("care-logs/{careLogId:guid}")]
    [ProducesResponseType(typeof(FieldCareLogDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldCareLogDto>> UpdateCareLog(
        Guid seasonId,
        Guid careLogId,
        [FromBody] UpsertFieldCareLogPayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(
            new UpdateFieldCareLogCommand(seasonId, careLogId, request),
            cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("care-logs/{careLogId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCareLog(
        Guid seasonId,
        Guid careLogId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteFieldCareLogCommand(seasonId, careLogId), cancellationToken);
        return NoContent();
    }

    // --- Irrigation & Rainfall Logs ---

    [HttpGet("water-logs")]
    [ProducesResponseType(typeof(SeasonWaterOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonWaterOverviewDto>> GetWaterLogs(
        Guid seasonId,
        [FromQuery] Guid? fieldId = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(new GetSeasonWaterLogsQuery(seasonId, fieldId), cancellationToken);
        return Ok(overview);
    }

    [HttpPost("water-logs")]
    [ProducesResponseType(typeof(WaterLogDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<WaterLogDto>> CreateWaterLog(
        Guid seasonId,
        [FromBody] UpsertWaterLogPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateWaterLogCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("water-logs/{waterLogId:guid}")]
    [ProducesResponseType(typeof(WaterLogDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WaterLogDto>> UpdateWaterLog(
        Guid seasonId,
        Guid waterLogId,
        [FromBody] UpsertWaterLogPayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(
            new UpdateWaterLogCommand(seasonId, waterLogId, request),
            cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("water-logs/{waterLogId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteWaterLog(
        Guid seasonId,
        Guid waterLogId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteWaterLogCommand(seasonId, waterLogId), cancellationToken);
        return NoContent();
    }

    // --- Oil Sales & ΦΠΑ ---

    [HttpGet("sales")]
    [ProducesResponseType(typeof(SeasonSalesOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonSalesOverviewDto>> GetSales(
        Guid seasonId,
        [FromQuery] Guid? fieldId = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(new GetSeasonOilSalesQuery(seasonId, fieldId), cancellationToken);
        return Ok(overview);
    }

    [HttpPost("sales")]
    [ProducesResponseType(typeof(OilSaleDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<OilSaleDto>> CreateSale(
        Guid seasonId,
        [FromBody] UpsertOilSalePayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateOilSaleCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("sales/{saleId:guid}")]
    [ProducesResponseType(typeof(OilSaleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OilSaleDto>> UpdateSale(
        Guid seasonId,
        Guid saleId,
        [FromBody] UpsertOilSalePayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(
            new UpdateOilSaleCommand(seasonId, saleId, request),
            cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("sales/{saleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSale(
        Guid seasonId,
        Guid saleId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteOilSaleCommand(seasonId, saleId), cancellationToken);
        return NoContent();
    }

    // --- Oil Rent & Misaka Deliveries ---

    [HttpPost("distributions")]
    [ProducesResponseType(typeof(OilDistributionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<OilDistributionDto>> CreateDistribution(
        Guid seasonId,
        [FromBody] CreateOilDistributionPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateOilDistributionCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpDelete("distributions/{distributionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDistribution(
        Guid seasonId,
        Guid distributionId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteOilDistributionCommand(seasonId, distributionId), cancellationToken);
        return NoContent();
    }
}
