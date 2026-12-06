using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Mill;

public record CreateSeasonMillCommand(Guid SeasonId, UpsertSeasonMillPayload Data) : IRequest<SeasonMillDto>;

public class CreateSeasonMillCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateSeasonMillCommand, SeasonMillDto>
{
    public async Task<SeasonMillDto> Handle(
        CreateSeasonMillCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        if (!isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can manage saved mills for this season.");
        }

        var trimmedName = request.Data.Name.Trim();
        var duplicate = await dbContext.SeasonMills
            .AnyAsync(m => m.SeasonId == request.SeasonId && m.Name.ToLower() == trimmedName.ToLower(), cancellationToken);

        if (duplicate)
        {
            throw new ConflictException($"Mill '{trimmedName}' already exists in this season.");
        }

        var mill = new SeasonMill
        {
            SeasonId = request.SeasonId
        };

        ApplyPayload(mill, request.Data);
        dbContext.SeasonMills.Add(mill);
        await dbContext.SaveChangesAsync(cancellationToken);

        return SeasonMillMapper.ToDto(mill);
    }

    internal static void ApplyPayload(SeasonMill entity, UpsertSeasonMillPayload data)
    {
        entity.Name = data.Name.Trim();
        entity.Location = string.IsNullOrWhiteSpace(data.Location) ? null : data.Location.Trim();
        entity.DefaultPaymentMethod = data.DefaultPaymentMethod;
        entity.DefaultRetainedPercent = data.DefaultPaymentMethod == MillPaymentMethod.Cash ? null : data.DefaultRetainedPercent;
        entity.DefaultCashRatePerKgOlives = data.DefaultPaymentMethod == MillPaymentMethod.OilRetention ? null : data.DefaultCashRatePerKgOlives;
        entity.DefaultCashVatRate = data.DefaultPaymentMethod == MillPaymentMethod.OilRetention ? 0m : data.DefaultCashVatRate;
        entity.DefaultExtractionTempClass = data.DefaultExtractionTempClass;
        entity.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
    }
}

public record UpdateSeasonMillCommand(Guid SeasonId, Guid MillId, UpsertSeasonMillPayload Data)
    : IRequest<SeasonMillDto>;

public class UpdateSeasonMillCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateSeasonMillCommand, SeasonMillDto>
{
    public async Task<SeasonMillDto> Handle(
        UpdateSeasonMillCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        if (!isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can update saved mills for this season.");
        }

        var mill = await dbContext.SeasonMills
            .FirstOrDefaultAsync(m => m.Id == request.MillId && m.SeasonId == request.SeasonId, cancellationToken)
            ?? throw new NotFoundException("Saved mill was not found in this season.");

        CreateSeasonMillCommandHandler.ApplyPayload(mill, request.Data);
        await dbContext.SaveChangesAsync(cancellationToken);

        return SeasonMillMapper.ToDto(mill);
    }
}

public record DeleteSeasonMillCommand(Guid SeasonId, Guid MillId) : IRequest;

public class DeleteSeasonMillCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteSeasonMillCommand>
{
    public async Task Handle(DeleteSeasonMillCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        if (!isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can delete saved mills for this season.");
        }

        var mill = await dbContext.SeasonMills
            .FirstOrDefaultAsync(m => m.Id == request.MillId && m.SeasonId == request.SeasonId, cancellationToken)
            ?? throw new NotFoundException("Saved mill was not found in this season.");

        dbContext.SeasonMills.Remove(mill);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
