using Microsoft.EntityFrameworkCore;
using Ventema.Domain.Entities;

namespace Ventema.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<UserProfile> UserProfiles { get; }
    DbSet<Field> Fields { get; }
    DbSet<FieldTreeGroup> FieldTreeGroups { get; }
    DbSet<FieldStakeholder> FieldStakeholders { get; }
    DbSet<HarvestSeason> HarvestSeasons { get; }
    DbSet<SeasonFieldPlan> SeasonFieldPlans { get; }
    DbSet<HarvestLog> HarvestLogs { get; }
    DbSet<MillBatch> MillBatches { get; }
    DbSet<SeasonMill> SeasonMills { get; }
    DbSet<MillBatchField> MillBatchFields { get; }
    DbSet<FieldCareLog> FieldCareLogs { get; }
    DbSet<WaterLog> WaterLogs { get; }
    DbSet<OilSale> OilSales { get; }
    DbSet<OilDistribution> OilDistributions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
