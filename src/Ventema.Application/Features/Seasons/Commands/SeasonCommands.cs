using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Seasons;

public record CreateHarvestSeasonCommand(
    int StartYear,
    int? EndYear = null,
    string? Name = null,
    string? Notes = null) : IRequest<HarvestSeasonDto>;

public class CreateHarvestSeasonCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateHarvestSeasonCommand, HarvestSeasonDto>
{
    public async Task<HarvestSeasonDto> Handle(
        CreateHarvestSeasonCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var owner = await dbContext.UserProfiles
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Producer profile was not found.");

        var endYear = request.EndYear ?? (request.StartYear + 1);
        var name = string.IsNullOrWhiteSpace(request.Name)
            ? $"{request.StartYear}-{endYear}"
            : request.Name.Trim();

        var exists = await dbContext.HarvestSeasons
            .AnyAsync(s => s.OwnerId == userId && s.Name == name, cancellationToken);

        if (exists)
        {
            throw new ConflictException($"Season '{name}' already exists.");
        }

        var season = new HarvestSeason
        {
            OwnerId = userId,
            Owner = owner,
            Name = name,
            StartYear = request.StartYear,
            EndYear = endYear,
            Status = SeasonStatus.Active,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        dbContext.HarvestSeasons.Add(season);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new HarvestSeasonDto(
            season.Id,
            season.OwnerId,
            owner.DisplayName,
            true,
            season.Name,
            season.StartYear,
            season.EndYear,
            season.Status,
            season.Notes);
    }
}

public record UpdateSeasonStatusCommand(Guid SeasonId, SeasonStatus Status, string? Notes) : IRequest<HarvestSeasonDto>;

public class UpdateSeasonStatusCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateSeasonStatusCommand, HarvestSeasonDto>
{
    public async Task<HarvestSeasonDto> Handle(
        UpdateSeasonStatusCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (season, isOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext,
            request.SeasonId,
            userId,
            asTracking: true,
            cancellationToken);

        if (!isOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can modify season status.");
        }

        season.Status = request.Status;
        season.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);

        return new HarvestSeasonDto(
            season.Id,
            season.OwnerId,
            season.Owner.DisplayName,
            true,
            season.Name,
            season.StartYear,
            season.EndYear,
            season.Status,
            season.Notes);
    }
}

public record UpsertSeasonFieldPlanCommand(
    Guid SeasonId,
    Guid FieldId,
    FieldPlanStatus Status = FieldPlanStatus.Planned,
    DateOnly? PlannedStartDate = null,
    decimal? EstimatedSacks = null,
    int? PriorityOrder = null,
    string? Notes = null) : IRequest<SeasonFieldPlanDto>;

public class UpsertSeasonFieldPlanCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    IMediator mediator)
    : IRequestHandler<UpsertSeasonFieldPlanCommand, SeasonFieldPlanDto>
{
    public async Task<SeasonFieldPlanDto> Handle(
        UpsertSeasonFieldPlanCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var existing = await dbContext.SeasonFieldPlans
            .FirstOrDefaultAsync(
                p => p.SeasonId == request.SeasonId && p.FieldId == request.FieldId,
                cancellationToken);

        if (existing is null)
        {
            var nextPriority = request.PriorityOrder;
            if (!nextPriority.HasValue)
            {
                var maxOrder = await dbContext.SeasonFieldPlans
                    .Where(p => p.SeasonId == request.SeasonId)
                    .Select(p => (int?)p.PriorityOrder)
                    .MaxAsync(cancellationToken) ?? 0;
                nextPriority = maxOrder + 1;
            }

            existing = new SeasonFieldPlan
            {
                SeasonId = request.SeasonId,
                FieldId = request.FieldId,
                PriorityOrder = nextPriority.Value,
                PlannedStartDate = request.PlannedStartDate,
                Status = request.Status,
                EstimatedSacks = request.EstimatedSacks,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
            };
            dbContext.SeasonFieldPlans.Add(existing);
        }
        else
        {
            if (request.PriorityOrder.HasValue)
            {
                existing.PriorityOrder = request.PriorityOrder.Value;
            }
            existing.PlannedStartDate = request.PlannedStartDate;
            existing.Status = request.Status;
            existing.EstimatedSacks = request.EstimatedSacks;
            existing.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var updatedPlans = await mediator.Send(
            new GetSeasonPlannerQuery(request.SeasonId, IncludeWeather: false),
            cancellationToken);

        return updatedPlans.First(p => p.Id == existing.Id);
    }
}

public record ReorderSeasonFieldPlansCommand(
    Guid SeasonId,
    IReadOnlyList<Guid> OrderedPlanIds) : IRequest<IReadOnlyList<SeasonFieldPlanDto>>;

public class ReorderSeasonFieldPlansCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    IMediator mediator)
    : IRequestHandler<ReorderSeasonFieldPlansCommand, IReadOnlyList<SeasonFieldPlanDto>>
{
    public async Task<IReadOnlyList<SeasonFieldPlanDto>> Handle(
        ReorderSeasonFieldPlansCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var editableFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Editor, cancellationToken);

        var plans = await dbContext.SeasonFieldPlans
            .Where(p => p.SeasonId == request.SeasonId && editableFieldIds.Contains(p.FieldId))
            .ToListAsync(cancellationToken);

        var orderMap = request.OrderedPlanIds
            .Select((id, idx) => (id, order: idx + 1))
            .ToDictionary(x => x.id, x => x.order);

        var fallbackOrder = orderMap.Count + 1;
        foreach (var p in plans.OrderBy(x => x.PriorityOrder))
        {
            p.PriorityOrder = orderMap.TryGetValue(p.Id, out var newOrder)
                ? newOrder
                : fallbackOrder++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await mediator.Send(new GetSeasonPlannerQuery(request.SeasonId, IncludeWeather: true), cancellationToken);
    }
}

public record RemoveSeasonFieldPlanCommand(Guid SeasonId, Guid PlanId) : IRequest;

public class RemoveSeasonFieldPlanCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<RemoveSeasonFieldPlanCommand>
{
    public async Task Handle(RemoveSeasonFieldPlanCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var plan = await dbContext.SeasonFieldPlans
            .FirstOrDefaultAsync(p => p.Id == request.PlanId && p.SeasonId == request.SeasonId, cancellationToken)
            ?? throw new NotFoundException("Field plan entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, plan.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        dbContext.SeasonFieldPlans.Remove(plan);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
