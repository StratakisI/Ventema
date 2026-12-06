using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Fields;

public static class FieldAccessEvaluator
{
    public static FieldAccessRole? ResolveUserRole(Field field, Guid userId)
    {
        if (field.OwnerId == userId)
        {
            return FieldAccessRole.Owner;
        }

        var stakeholder = field.Stakeholders.FirstOrDefault(s => s.UserId == userId);
        return stakeholder?.AccessRole;
    }

    public static async Task<(Field Field, FieldAccessRole Role)> LoadFieldWithRequiredRoleAsync(
        IApplicationDbContext dbContext,
        Guid fieldId,
        Guid userId,
        FieldAccessRole minimumRole,
        bool includeDetails = false,
        bool asTracking = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Field> query = dbContext.Fields
            .Include(f => f.Owner)
            .Include(f => f.Stakeholders)
                .ThenInclude(s => s.User);

        if (includeDetails)
        {
            query = query.Include(f => f.TreeGroups);
        }

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        var field = await query.FirstOrDefaultAsync(f => f.Id == fieldId, cancellationToken)
            ?? throw new NotFoundException("Field was not found.");

        var role = ResolveUserRole(field, userId)
            ?? throw new ForbiddenAccessException("You do not have access to this field.");

        if (role < minimumRole)
        {
            throw new ForbiddenAccessException("You do not have permission to perform this action on this field.");
        }

        return (field, role);
    }
}
