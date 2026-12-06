using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Water;

public record CreateWaterLogCommand(Guid SeasonId, UpsertWaterLogPayload Data) : IRequest<WaterLogDto>;

public class CreateWaterLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateWaterLogCommand, WaterLogDto>
{
    public async Task<WaterLogDto> Handle(
        CreateWaterLogCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var entity = new WaterLog
        {
            SeasonId = request.SeasonId
        };

        WaterLogMapper.ApplyPayload(entity, request.Data, field);
        dbContext.WaterLogs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return WaterLogMapper.ToDto(entity, field.Name);
    }
}

public record UpdateWaterLogCommand(Guid SeasonId, Guid WaterLogId, UpsertWaterLogPayload Data)
    : IRequest<WaterLogDto>;

public class UpdateWaterLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateWaterLogCommand, WaterLogDto>
{
    public async Task<WaterLogDto> Handle(
        UpdateWaterLogCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var entity = await dbContext.WaterLogs
            .FirstOrDefaultAsync(
                w => w.Id == request.WaterLogId && w.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Water log entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, entity.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var (targetField, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        WaterLogMapper.ApplyPayload(entity, request.Data, targetField);
        await dbContext.SaveChangesAsync(cancellationToken);

        return WaterLogMapper.ToDto(entity, targetField.Name);
    }
}

public record DeleteWaterLogCommand(Guid SeasonId, Guid WaterLogId) : IRequest;

public class DeleteWaterLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteWaterLogCommand>
{
    public async Task Handle(DeleteWaterLogCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var entity = await dbContext.WaterLogs
            .FirstOrDefaultAsync(
                w => w.Id == request.WaterLogId && w.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Water log entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, entity.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        dbContext.WaterLogs.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
