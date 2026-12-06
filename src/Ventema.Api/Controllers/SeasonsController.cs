using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ventema.Application.Features.Harvests;
using Ventema.Application.Features.Mill;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Enums;

namespace Ventema.Api.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/seasons")]
public class SeasonsController(IMediator mediator) : ControllerBase
{
    public record CreateSeasonRequest(int StartYear, int? EndYear = null, string? Name = null, string? Notes = null);
    public record UpdateSeasonStatusRequest(SeasonStatus Status, string? Notes = null);
    public record UpsertFieldPlanRequest(
        Guid FieldId,
        FieldPlanStatus Status = FieldPlanStatus.Planned,
        DateOnly? PlannedStartDate = null,
        decimal? EstimatedSacks = null,
        int? PriorityOrder = null,
        string? Notes = null);
    public record ReorderPlansRequest(IReadOnlyList<Guid> OrderedPlanIds);

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<HarvestSeasonDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HarvestSeasonDto>>> GetSeasons(CancellationToken cancellationToken)
    {
        var seasons = await mediator.Send(new GetMySeasonsQuery(), cancellationToken);
        return Ok(seasons);
    }

    [HttpPost]
    [ProducesResponseType(typeof(HarvestSeasonDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<HarvestSeasonDto>> CreateSeason(
        [FromBody] CreateSeasonRequest request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(
            new CreateHarvestSeasonCommand(request.StartYear, request.EndYear, request.Name, request.Notes),
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("{seasonId:guid}/status")]
    [ProducesResponseType(typeof(HarvestSeasonDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HarvestSeasonDto>> UpdateStatus(
        Guid seasonId,
        [FromBody] UpdateSeasonStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(
            new UpdateSeasonStatusCommand(seasonId, request.Status, request.Notes),
            cancellationToken);
        return Ok(updated);
    }

    // --- Harvest Planner ---

    [HttpGet("{seasonId:guid}/planner")]
    [ProducesResponseType(typeof(IReadOnlyList<SeasonFieldPlanDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SeasonFieldPlanDto>>> GetPlanner(
        Guid seasonId,
        [FromQuery] bool includeWeather = true,
        CancellationToken cancellationToken = default)
    {
        var plans = await mediator.Send(new GetSeasonPlannerQuery(seasonId, includeWeather), cancellationToken);
        return Ok(plans);
    }

    [HttpPut("{seasonId:guid}/planner")]
    [ProducesResponseType(typeof(SeasonFieldPlanDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonFieldPlanDto>> UpsertFieldPlan(
        Guid seasonId,
        [FromBody] UpsertFieldPlanRequest request,
        CancellationToken cancellationToken)
    {
        var saved = await mediator.Send(
            new UpsertSeasonFieldPlanCommand(
                seasonId,
                request.FieldId,
                request.Status,
                request.PlannedStartDate,
                request.EstimatedSacks,
                request.PriorityOrder,
                request.Notes),
            cancellationToken);
        return Ok(saved);
    }

    [HttpPut("{seasonId:guid}/planner/reorder")]
    [ProducesResponseType(typeof(IReadOnlyList<SeasonFieldPlanDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SeasonFieldPlanDto>>> ReorderPlanner(
        Guid seasonId,
        [FromBody] ReorderPlansRequest request,
        CancellationToken cancellationToken)
    {
        var reordered = await mediator.Send(
            new ReorderSeasonFieldPlansCommand(seasonId, request.OrderedPlanIds),
            cancellationToken);
        return Ok(reordered);
    }

    [HttpDelete("{seasonId:guid}/planner/{planId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveFieldPlan(
        Guid seasonId,
        Guid planId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new RemoveSeasonFieldPlanCommand(seasonId, planId), cancellationToken);
        return NoContent();
    }

    // --- Granular Harvest Logs ---

    [HttpGet("{seasonId:guid}/harvest-logs")]
    [ProducesResponseType(typeof(SeasonHarvestOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonHarvestOverviewDto>> GetHarvestLogs(
        Guid seasonId,
        [FromQuery] Guid? fieldId = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(new GetHarvestLogsQuery(seasonId, fieldId), cancellationToken);
        return Ok(overview);
    }

    [HttpPost("{seasonId:guid}/harvest-logs")]
    [ProducesResponseType(typeof(HarvestLogDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<HarvestLogDto>> CreateHarvestLog(
        Guid seasonId,
        [FromBody] UpsertHarvestLogPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateHarvestLogCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{seasonId:guid}/harvest-logs/{logId:guid}")]
    [ProducesResponseType(typeof(HarvestLogDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HarvestLogDto>> UpdateHarvestLog(
        Guid seasonId,
        Guid logId,
        [FromBody] UpsertHarvestLogPayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(new UpdateHarvestLogCommand(seasonId, logId, request), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{seasonId:guid}/harvest-logs/{logId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHarvestLog(
        Guid seasonId,
        Guid logId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteHarvestLogCommand(seasonId, logId), cancellationToken);
        return NoContent();
    }

    // --- Olive Mill Batches ---

    [HttpGet("{seasonId:guid}/mill-batches")]
    [ProducesResponseType(typeof(SeasonMillOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonMillOverviewDto>> GetMillBatches(
        Guid seasonId,
        [FromQuery] Guid? fieldId = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await mediator.Send(new GetMillBatchesQuery(seasonId, fieldId), cancellationToken);
        return Ok(overview);
    }

    [HttpPost("{seasonId:guid}/mill-batches")]
    [ProducesResponseType(typeof(MillBatchDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MillBatchDto>> CreateMillBatch(
        Guid seasonId,
        [FromBody] UpsertMillBatchPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateMillBatchCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{seasonId:guid}/mill-batches/{batchId:guid}")]
    [ProducesResponseType(typeof(MillBatchDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MillBatchDto>> UpdateMillBatch(
        Guid seasonId,
        Guid batchId,
        [FromBody] UpsertMillBatchPayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(new UpdateMillBatchCommand(seasonId, batchId, request), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{seasonId:guid}/mill-batches/{batchId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteMillBatch(
        Guid seasonId,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteMillBatchCommand(seasonId, batchId), cancellationToken);
        return NoContent();
    }

    // --- Saved Olive Mills (Per Season Tariffs) ---

    [HttpGet("{seasonId:guid}/mills")]
    [ProducesResponseType(typeof(IReadOnlyList<SeasonMillDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SeasonMillDto>>> GetSeasonMills(
        Guid seasonId,
        CancellationToken cancellationToken)
    {
        var mills = await mediator.Send(new GetSeasonMillsQuery(seasonId), cancellationToken);
        return Ok(mills);
    }

    [HttpPost("{seasonId:guid}/mills")]
    [ProducesResponseType(typeof(SeasonMillDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SeasonMillDto>> CreateSeasonMill(
        Guid seasonId,
        [FromBody] UpsertSeasonMillPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateSeasonMillCommand(seasonId, request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{seasonId:guid}/mills/{millId:guid}")]
    [ProducesResponseType(typeof(SeasonMillDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SeasonMillDto>> UpdateSeasonMill(
        Guid seasonId,
        Guid millId,
        [FromBody] UpsertSeasonMillPayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(new UpdateSeasonMillCommand(seasonId, millId, request), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{seasonId:guid}/mills/{millId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSeasonMill(
        Guid seasonId,
        Guid millId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteSeasonMillCommand(seasonId, millId), cancellationToken);
        return NoContent();
    }
}
