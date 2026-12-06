using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Seasons;

public static class SeasonAccessEvaluator
{
    public static async Task<(HarvestSeason Season, bool IsSeasonOwner)> LoadAccessibleSeasonAsync(
        IApplicationDbContext dbContext,
        Guid seasonId,
        Guid userId,
        bool asTracking = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<HarvestSeason> query = dbContext.HarvestSeasons.Include(s => s.Owner);
        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        var season = await query.FirstOrDefaultAsync(s => s.Id == seasonId, cancellationToken)
            ?? throw new NotFoundException("Harvest season was not found.");

        if (season.OwnerId == userId)
        {
            return (season, true);
        }

        var sharesFieldWithOwner = await dbContext.Fields
            .AsNoTracking()
            .AnyAsync(
                f => f.OwnerId == season.OwnerId && f.Stakeholders.Any(st => st.UserId == userId),
                cancellationToken);

        if (!sharesFieldWithOwner)
        {
            throw new ForbiddenAccessException("You do not have access to this harvest season.");
        }

        return (season, false);
    }

    public static async Task<HashSet<Guid>> GetAccessibleFieldIdsAsync(
        IApplicationDbContext dbContext,
        Guid userId,
        FieldAccessRole minimumRole = FieldAccessRole.Viewer,
        CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.Fields
            .AsNoTracking()
            .Where(f =>
                f.OwnerId == userId ||
                f.Stakeholders.Any(s => s.UserId == userId && s.AccessRole >= minimumRole))
            .Select(f => f.Id)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }
}
