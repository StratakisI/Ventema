using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ventema.Application.Features.Fields;
using Ventema.Domain.Enums;

namespace Ventema.Api.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/fields")]
public class FieldsController(IMediator mediator) : ControllerBase
{
    public record AddStakeholderRequest(
        string? ExternalName,
        string? Email,
        FieldAccessRole AccessRole,
        StakeholderRelationship RelationshipType,
        decimal NetOilSharePercent,
        decimal ExpenseSharePercent);

    public record UpdateStakeholderRequest(
        string? ExternalName,
        FieldAccessRole AccessRole,
        StakeholderRelationship RelationshipType,
        decimal NetOilSharePercent,
        decimal ExpenseSharePercent);

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<FieldSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FieldSummaryDto>>> GetMyFields(CancellationToken cancellationToken)
    {
        var fields = await mediator.Send(new GetMyFieldsQuery(), cancellationToken);
        return Ok(fields);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(FieldDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var field = await mediator.Send(new GetFieldByIdQuery(id), cancellationToken);
        return Ok(field);
    }

    [HttpPost]
    [ProducesResponseType(typeof(FieldDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<FieldDetailDto>> Create(
        [FromBody] UpsertFieldPayload request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(new CreateFieldCommand(request), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id, version = "1.0" }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(FieldDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldDetailDto>> Update(
        Guid id,
        [FromBody] UpsertFieldPayload request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(new UpdateFieldCommand(id, request), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteFieldCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/weather")]
    [ProducesResponseType(typeof(FieldWeatherForecastDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldWeatherForecastDto>> GetWeather(Guid id, CancellationToken cancellationToken)
    {
        var forecast = await mediator.Send(new GetFieldWeatherQuery(id), cancellationToken);
        return Ok(forecast);
    }

    [HttpPost("{id:guid}/stakeholders")]
    [ProducesResponseType(typeof(FieldStakeholderDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<FieldStakeholderDto>> AddStakeholder(
        Guid id,
        [FromBody] AddStakeholderRequest request,
        CancellationToken cancellationToken)
    {
        var created = await mediator.Send(
            new AddFieldStakeholderCommand(
                id,
                request.ExternalName,
                request.Email,
                request.AccessRole,
                request.RelationshipType,
                request.NetOilSharePercent,
                request.ExpenseSharePercent),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}/stakeholders/{stakeholderId:guid}")]
    [ProducesResponseType(typeof(FieldStakeholderDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldStakeholderDto>> UpdateStakeholder(
        Guid id,
        Guid stakeholderId,
        [FromBody] UpdateStakeholderRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(
            new UpdateFieldStakeholderCommand(
                id,
                stakeholderId,
                request.ExternalName,
                request.AccessRole,
                request.RelationshipType,
                request.NetOilSharePercent,
                request.ExpenseSharePercent),
            cancellationToken);

        return Ok(updated);
    }

    [HttpDelete("{id:guid}/stakeholders/{stakeholderId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveStakeholder(
        Guid id,
        Guid stakeholderId,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new RemoveFieldStakeholderCommand(id, stakeholderId), cancellationToken);
        return NoContent();
    }

    [HttpPost("invitations/{token}/accept")]
    [ProducesResponseType(typeof(FieldDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FieldDetailDto>> AcceptInvitation(
        string token,
        CancellationToken cancellationToken)
    {
        var field = await mediator.Send(new AcceptFieldInvitationCommand(token), cancellationToken);
        return Ok(field);
    }
}
