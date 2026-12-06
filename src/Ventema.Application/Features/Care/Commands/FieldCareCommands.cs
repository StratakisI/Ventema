using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Care;

public record CreateFieldCareLogCommand(Guid SeasonId, UpsertFieldCareLogPayload Data) : IRequest<FieldCareLogDto>;

public class CreateFieldCareLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateFieldCareLogCommand, FieldCareLogDto>
{
    public async Task<FieldCareLogDto> Handle(
        CreateFieldCareLogCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var entity = new FieldCareLog
        {
            SeasonId = request.SeasonId
        };

        FieldCareMapper.ApplyPayload(entity, request.Data);
        dbContext.FieldCareLogs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return FieldCareMapper.ToDto(entity, field.Name);
    }
}

public record UpdateFieldCareLogCommand(Guid SeasonId, Guid CareLogId, UpsertFieldCareLogPayload Data)
    : IRequest<FieldCareLogDto>;

public class UpdateFieldCareLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateFieldCareLogCommand, FieldCareLogDto>
{
    public async Task<FieldCareLogDto> Handle(
        UpdateFieldCareLogCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var entity = await dbContext.FieldCareLogs
            .Include(c => c.Field)
            .FirstOrDefaultAsync(
                c => c.Id == request.CareLogId && c.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Field care entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, entity.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var fieldName = entity.Field?.Name;
        if (request.Data.FieldId != entity.FieldId)
        {
            var (newField, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
            fieldName = newField.Name;
        }

        FieldCareMapper.ApplyPayload(entity, request.Data);
        await dbContext.SaveChangesAsync(cancellationToken);

        return FieldCareMapper.ToDto(entity, fieldName);
    }
}

public record DeleteFieldCareLogCommand(Guid SeasonId, Guid CareLogId) : IRequest;

public class DeleteFieldCareLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteFieldCareLogCommand>
{
    public async Task Handle(DeleteFieldCareLogCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var entity = await dbContext.FieldCareLogs
            .FirstOrDefaultAsync(
                c => c.Id == request.CareLogId && c.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Field care entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, entity.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        dbContext.FieldCareLogs.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
