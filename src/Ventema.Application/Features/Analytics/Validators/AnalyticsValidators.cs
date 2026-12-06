using FluentValidation;

namespace Ventema.Application.Features.Analytics;

public class GetSeasonAnalyticsQueryValidator : AbstractValidator<GetSeasonAnalyticsQuery>
{
    public GetSeasonAnalyticsQueryValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.AssumedFamilyDailyWage).InclusiveBetween(0m, 500m);
    }
}

public class GetFieldSettlementReportQueryValidator : AbstractValidator<GetFieldSettlementReportQuery>
{
    public GetFieldSettlementReportQueryValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.FieldId).NotEmpty();
    }
}
