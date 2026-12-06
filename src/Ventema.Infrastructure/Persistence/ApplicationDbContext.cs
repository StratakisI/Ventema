using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Common;
using Ventema.Domain.Entities;

namespace Ventema.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Field> Fields => Set<Field>();
    public DbSet<FieldTreeGroup> FieldTreeGroups => Set<FieldTreeGroup>();
    public DbSet<FieldStakeholder> FieldStakeholders => Set<FieldStakeholder>();
    public DbSet<HarvestSeason> HarvestSeasons => Set<HarvestSeason>();
    public DbSet<SeasonFieldPlan> SeasonFieldPlans => Set<SeasonFieldPlan>();
    public DbSet<HarvestLog> HarvestLogs => Set<HarvestLog>();
    public DbSet<MillBatch> MillBatches => Set<MillBatch>();
    public DbSet<SeasonMill> SeasonMills => Set<SeasonMill>();
    public DbSet<MillBatchField> MillBatchFields => Set<MillBatchField>();
    public DbSet<FieldCareLog> FieldCareLogs => Set<FieldCareLog>();
    public DbSet<WaterLog> WaterLogs => Set<WaterLog>();
    public DbSet<OilSale> OilSales => Set<OilSale>();
    public DbSet<OilDistribution> OilDistributions => Set<OilDistribution>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.Id == Guid.Empty)
            {
                entry.Entity.Id = Guid.CreateVersion7();
            }

            if (entry.Entity is BaseAuditableEntity auditable)
            {
                if (entry.State == EntityState.Added)
                {
                    auditable.CreatedAtUtc = utcNow;
                    auditable.UpdatedAtUtc = utcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    auditable.UpdatedAtUtc = utcNow;
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
