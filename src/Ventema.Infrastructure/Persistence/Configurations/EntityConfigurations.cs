using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ventema.Domain.Entities;

namespace Ventema.Infrastructure.Persistence.Configurations;

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();

        builder.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PreferredLanguage).HasMaxLength(10).IsRequired();
        builder.Property(x => x.DefaultVatRate).HasPrecision(5, 2);
        builder.Property(x => x.DefaultSackWeightKg).HasPrecision(8, 2);
        builder.Property(x => x.DefaultCrateWeightKg).HasPrecision(8, 2);
    }
}

public class FieldConfiguration : IEntityTypeConfiguration<Field>
{
    public void Configure(EntityTypeBuilder<Field> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.AnnualRentCash).HasPrecision(12, 2);
        builder.Property(x => x.RentOilKgPerTree).HasPrecision(8, 3);
        builder.Property(x => x.LandlordName).HasMaxLength(150);
        builder.Property(x => x.AreaStremmata).HasPrecision(10, 3);
        builder.Property(x => x.BoundaryGeoJson).HasColumnType("jsonb");
        builder.Property(x => x.PrimaryVariety).HasMaxLength(100);
        builder.Property(x => x.SoilNotes).HasMaxLength(500);
        builder.Property(x => x.AccessNotes).HasMaxLength(500);
        builder.Property(x => x.LimiterFlowLph).HasPrecision(8, 2);
        builder.Property(x => x.Notes).HasMaxLength(2000);

        builder.HasOne(x => x.Owner)
            .WithMany(u => u.OwnedFields)
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class FieldTreeGroupConfiguration : IEntityTypeConfiguration<FieldTreeGroup>
{
    public void Configure(EntityTypeBuilder<FieldTreeGroup> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Label).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Variety).HasMaxLength(100);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.TreeGroups)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class FieldStakeholderConfiguration : IEntityTypeConfiguration<FieldStakeholder>
{
    public void Configure(EntityTypeBuilder<FieldStakeholder> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ExternalName).HasMaxLength(150);
        builder.Property(x => x.ExternalEmail).HasMaxLength(256);
        builder.Property(x => x.InvitationToken).HasMaxLength(128);
        builder.Property(x => x.NetOilSharePercent).HasPrecision(5, 2);
        builder.Property(x => x.ExpenseSharePercent).HasPrecision(5, 2);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.Stakeholders)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany(u => u.FieldCollaborations)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class HarvestSeasonConfiguration : IEntityTypeConfiguration<HarvestSeason>
{
    public void Configure(EntityTypeBuilder<HarvestSeason> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);

        builder.HasIndex(x => new { x.OwnerId, x.Name }).IsUnique();

        builder.HasOne(x => x.Owner)
            .WithMany(u => u.Seasons)
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SeasonFieldPlanConfiguration : IEntityTypeConfiguration<SeasonFieldPlan>
{
    public void Configure(EntityTypeBuilder<SeasonFieldPlan> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.EstimatedSacks).HasPrecision(10, 2);
        builder.Property(x => x.Notes).HasMaxLength(1000);

        builder.HasIndex(x => new { x.SeasonId, x.FieldId }).IsUnique();

        builder.HasOne(x => x.Season)
            .WithMany(s => s.FieldPlans)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.SeasonPlans)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class HarvestLogConfiguration : IEntityTypeConfiguration<HarvestLog>
{
    public void Configure(EntityTypeBuilder<HarvestLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CrewName).HasMaxLength(120);
        builder.Property(x => x.ContainerCount).HasPrecision(10, 2);
        builder.Property(x => x.UnitWeightKg).HasPrecision(8, 2);
        builder.Property(x => x.EstimatedTotalKg).HasPrecision(12, 2);
        builder.Property(x => x.PaidWorkerDays).HasPrecision(8, 2);
        builder.Property(x => x.LaborTotalCost).HasPrecision(12, 2);
        builder.Property(x => x.UnpaidFamilyWorkerDays).HasPrecision(8, 2);
        builder.Property(x => x.Notes).HasMaxLength(1500);

        builder.HasIndex(x => new { x.SeasonId, x.FieldId, x.HarvestDate });

        builder.HasOne(x => x.Field)
            .WithMany(f => f.HarvestLogs)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Season)
            .WithMany(s => s.HarvestLogs)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.LoggedByUser)
            .WithMany()
            .HasForeignKey(x => x.LoggedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SeasonMillConfiguration : IEntityTypeConfiguration<SeasonMill>
{
    public void Configure(EntityTypeBuilder<SeasonMill> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200);
        builder.Property(x => x.DefaultRetainedPercent).HasPrecision(5, 2);
        builder.Property(x => x.DefaultCashRatePerKgOlives).HasPrecision(8, 4);
        builder.Property(x => x.DefaultCashVatRate).HasPrecision(5, 2);
        builder.Property(x => x.Notes).HasMaxLength(1000);

        builder.HasIndex(x => new { x.SeasonId, x.Name }).IsUnique();

        builder.HasOne(x => x.Season)
            .WithMany(s => s.Mills)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class MillBatchConfiguration : IEntityTypeConfiguration<MillBatch>
{
    public void Configure(EntityTypeBuilder<MillBatch> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.MillName).HasMaxLength(200);
        builder.Property(x => x.OlivesWeightKg).HasPrecision(12, 2);
        builder.Property(x => x.OilProducedKg).HasPrecision(12, 2);
        builder.Property(x => x.YieldPercent).HasPrecision(6, 2);
        builder.Property(x => x.MillRetainedOilKg).HasPrecision(12, 2);
        builder.Property(x => x.MillRetainedPercent).HasPrecision(5, 2);
        builder.Property(x => x.MillCashFeeNet).HasPrecision(12, 2);
        builder.Property(x => x.MillCashVatAmount).HasPrecision(12, 2);
        builder.Property(x => x.MillCashFeeTotal).HasPrecision(12, 2);
        builder.Property(x => x.NetOilReceivedKg).HasPrecision(12, 2);
        builder.Property(x => x.AcidityPercent).HasPrecision(5, 2);
        builder.Property(x => x.ExtractionTempCelsius).HasPrecision(5, 1);
        builder.Property(x => x.Notes).HasMaxLength(1500);

        builder.HasOne(x => x.Season)
            .WithMany(s => s.MillBatches)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SeasonMill)
            .WithMany(m => m.Batches)
            .HasForeignKey(x => x.SeasonMillId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MillBatchFieldConfiguration : IEntityTypeConfiguration<MillBatchField>
{
    public void Configure(EntityTypeBuilder<MillBatchField> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.SharePercent).HasPrecision(6, 3);
        builder.Property(x => x.AllocatedOlivesKg).HasPrecision(12, 2);
        builder.Property(x => x.AllocatedGrossOilKg).HasPrecision(12, 2);
        builder.Property(x => x.AllocatedNetOilKg).HasPrecision(12, 2);
        builder.Property(x => x.AllocatedCashFee).HasPrecision(12, 2);

        builder.HasIndex(x => new { x.MillBatchId, x.FieldId }).IsUnique();

        builder.HasOne(x => x.MillBatch)
            .WithMany(m => m.FieldAllocations)
            .HasForeignKey(x => x.MillBatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.MillBatchAllocations)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class FieldCareLogConfiguration : IEntityTypeConfiguration<FieldCareLog>
{
    public void Configure(EntityTypeBuilder<FieldCareLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProductName).HasMaxLength(200);
        builder.Property(x => x.TargetPestOrPurpose).HasMaxLength(200);
        builder.Property(x => x.QuantityApplied).HasPrecision(10, 2);
        builder.Property(x => x.QuantityUnit).HasMaxLength(40);
        builder.Property(x => x.LaborDays).HasPrecision(8, 2);
        builder.Property(x => x.NetCost).HasPrecision(12, 2);
        builder.Property(x => x.VatRate).HasPrecision(5, 2);
        builder.Property(x => x.VatAmount).HasPrecision(12, 2);
        builder.Property(x => x.TotalCost).HasPrecision(12, 2);
        builder.Property(x => x.Notes).HasMaxLength(1500);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.CareLogs)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Season)
            .WithMany(s => s.CareLogs)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WaterLogConfiguration : IEntityTypeConfiguration<WaterLog>
{
    public void Configure(EntityTypeBuilder<WaterLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.DurationHours).HasPrecision(8, 2);
        builder.Property(x => x.WaterVolumeCubicMeters).HasPrecision(12, 2);
        builder.Property(x => x.RainfallMm).HasPrecision(8, 2);
        builder.Property(x => x.Cost).HasPrecision(12, 2);
        builder.Property(x => x.Notes).HasMaxLength(1000);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.WaterLogs)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Season)
            .WithMany(s => s.WaterLogs)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OilSaleConfiguration : IEntityTypeConfiguration<OilSale>
{
    public void Configure(EntityTypeBuilder<OilSale> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BuyerName).HasMaxLength(200);
        builder.Property(x => x.QuantityOilKg).HasPrecision(12, 2);
        builder.Property(x => x.PricePerKgNet).HasPrecision(10, 2);
        builder.Property(x => x.SubtotalNet).HasPrecision(12, 2);
        builder.Property(x => x.VatRate).HasPrecision(5, 2);
        builder.Property(x => x.VatAmount).HasPrecision(12, 2);
        builder.Property(x => x.TotalGross).HasPrecision(12, 2);
        builder.Property(x => x.Notes).HasMaxLength(1500);

        builder.HasOne(x => x.Season)
            .WithMany(s => s.OilSales)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Field)
            .WithMany(f => f.DirectOilSales)
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class OilDistributionConfiguration : IEntityTypeConfiguration<OilDistribution>
{
    public void Configure(EntityTypeBuilder<OilDistribution> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RecipientName).HasMaxLength(200);
        builder.Property(x => x.QuantityOilKg).HasPrecision(12, 2);
        builder.Property(x => x.Notes).HasMaxLength(1500);

        builder.HasOne(x => x.Season)
            .WithMany()
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Field)
            .WithMany()
            .HasForeignKey(x => x.FieldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.SeasonId, x.FieldId });
    }
}
