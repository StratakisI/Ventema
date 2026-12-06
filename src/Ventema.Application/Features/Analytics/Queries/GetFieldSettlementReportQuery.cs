using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Common;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Analytics;

public record GetFieldSettlementReportQuery(Guid SeasonId, Guid FieldId) : IRequest<FieldSettlementReportDto>;

public class GetFieldSettlementReportQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetFieldSettlementReportQuery, FieldSettlementReportDto>
{
    public async Task<FieldSettlementReportDto> Handle(
        GetFieldSettlementReportQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (season, _) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.FieldId, userId, FieldAccessRole.Viewer, cancellationToken: cancellationToken);

        var allocations = await dbContext.MillBatchFields.AsNoTracking()
            .Where(a => a.FieldId == field.Id && a.MillBatch.SeasonId == season.Id)
            .ToListAsync(cancellationToken);

        var netOilKg = allocations.Sum(a => a.AllocatedNetOilKg);
        var millCash = allocations.Sum(a => a.AllocatedCashFee);

        var harvestLabor = await dbContext.HarvestLogs.AsNoTracking()
            .Where(h => h.FieldId == field.Id && h.SeasonId == season.Id)
            .SumAsync(h => h.LaborTotalCost ?? 0m, cancellationToken);

        var careCost = await dbContext.FieldCareLogs.AsNoTracking()
            .Where(c => c.FieldId == field.Id && c.SeasonId == season.Id)
            .SumAsync(c => c.TotalCost, cancellationToken);

        var irrigationCost = await dbContext.WaterLogs.AsNoTracking()
            .Where(w => w.FieldId == field.Id && w.SeasonId == season.Id && w.SourceType == WaterSourceType.Irrigation)
            .SumAsync(w => w.Cost ?? 0m, cancellationToken);

        var totalExpenses = harvestLabor + millCash + careCost + irrigationCost;

        var fieldSales = await dbContext.OilSales.AsNoTracking()
            .Where(s => s.FieldId == field.Id && s.SeasonId == season.Id)
            .ToListAsync(cancellationToken);

        var soldKg = fieldSales.Sum(s => s.QuantityOilKg);
        var revenueNet = fieldSales.Sum(s => s.SubtotalNet);

        var stakeholders = field.Stakeholders.OrderByDescending(s => s.NetOilSharePercent).ToList();
        var oilSharedOut = stakeholders.Sum(s => s.NetOilSharePercent);
        var expenseSharedOut = stakeholders.Sum(s => s.ExpenseSharePercent);

        var ownerOilPercent = Math.Max(0m, 100m - oilSharedOut);
        var ownerExpensePercent = Math.Max(0m, 100m - expenseSharedOut);

        SettlementPartyDto BuildParty(
            Guid? stakeholderId,
            Guid? partyUserId,
            string name,
            bool isOwner,
            StakeholderRelationship relationship,
            decimal oilPercent,
            decimal expensePercent)
        {
            var oilKg = Math.Round(netOilKg * oilPercent / 100m, 2, MidpointRounding.AwayFromZero);
            var revenue = Math.Round(revenueNet * oilPercent / 100m, 2, MidpointRounding.AwayFromZero);
            var expense = Math.Round(totalExpenses * expensePercent / 100m, 2, MidpointRounding.AwayFromZero);

            return new SettlementPartyDto(
                stakeholderId,
                partyUserId,
                name,
                isOwner,
                relationship,
                oilPercent,
                expensePercent,
                oilKg,
                OliveUnits.OilKgToLiters(oilKg),
                OliveUnits.OilKgToTins(oilKg),
                revenue,
                expense,
                revenue - expense);
        }

        var creatorRelationship = stakeholders.Any(s => s.RelationshipType == StakeholderRelationship.Owner)
            ? StakeholderRelationship.Manager
            : StakeholderRelationship.Owner;

        var parties = new List<SettlementPartyDto>
        {
            BuildParty(
                null,
                field.OwnerId,
                field.Owner?.DisplayName ?? string.Empty,
                true,
                creatorRelationship,
                ownerOilPercent,
                ownerExpensePercent)
        };

        parties.AddRange(stakeholders.Select(s => BuildParty(
            s.Id,
            s.UserId,
            s.User?.DisplayName ?? s.ExternalName ?? s.ExternalEmail ?? "Collaborator",
            false,
            s.RelationshipType,
            s.NetOilSharePercent,
            s.ExpenseSharePercent)));

        return new FieldSettlementReportDto(
            field.Id,
            field.Name,
            season.Id,
            season.Name,
            netOilKg,
            soldKg,
            revenueNet,
            totalExpenses,
            oilSharedOut <= 100m && expenseSharedOut <= 100m,
            parties);
    }
}
