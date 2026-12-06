using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Fields;

public record GetMyFieldsQuery : IRequest<IReadOnlyList<FieldSummaryDto>>;

public class GetMyFieldsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyFieldsQuery, IReadOnlyList<FieldSummaryDto>>
{
    public async Task<IReadOnlyList<FieldSummaryDto>> Handle(
        GetMyFieldsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var fields = await dbContext.Fields
            .AsNoTracking()
            .Include(f => f.Owner)
            .Include(f => f.Stakeholders)
            .Where(f => f.OwnerId == userId || f.Stakeholders.Any(s => s.UserId == userId))
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);

        return fields
            .Select(f =>
            {
                var role = FieldAccessEvaluator.ResolveUserRole(f, userId) ?? FieldAccessRole.Viewer;
                return FieldMapper.ToSummaryDto(f, role);
            })
            .ToList();
    }
}

public record GetFieldByIdQuery(Guid FieldId) : IRequest<FieldDetailDto>;

public class GetFieldByIdQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetFieldByIdQuery, FieldDetailDto>
{
    public async Task<FieldDetailDto> Handle(GetFieldByIdQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, role) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Viewer,
            includeDetails: true,
            asTracking: false,
            cancellationToken);

        return FieldMapper.ToDetailDto(field, role);
    }
}

public record GetFieldWeatherQuery(Guid FieldId) : IRequest<FieldWeatherForecastDto>;

public class GetFieldWeatherQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    IWeatherForecastService weatherService)
    : IRequestHandler<GetFieldWeatherQuery, FieldWeatherForecastDto>
{
    public async Task<FieldWeatherForecastDto> Handle(
        GetFieldWeatherQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Viewer,
            includeDetails: false,
            asTracking: false,
            cancellationToken);

        if (!field.PinLatitude.HasValue || !field.PinLongitude.HasValue)
        {
            return new FieldWeatherForecastDto(
                field.Id,
                null,
                null,
                FieldWeatherAdvisoryLevel.NoLocation,
                "NO_GPS_LOCATION",
                []);
        }

        var days = await weatherService.GetSevenDayForecastAsync(
            field.PinLatitude.Value,
            field.PinLongitude.Value,
            cancellationToken);

        var (level, code) = EvaluateFieldRainAccessAdvisory(field, days);

        return new FieldWeatherForecastDto(
            field.Id,
            field.PinLatitude,
            field.PinLongitude,
            level,
            code,
            days);
    }

    public static (FieldWeatherAdvisoryLevel Level, string Code) EvaluateFieldRainAccessAdvisory(
        Field field,
        IReadOnlyList<DailyForecastDto> days)
    {
        if (days.Count == 0)
        {
            return (FieldWeatherAdvisoryLevel.Favorable, "FORECAST_UNAVAILABLE");
        }

        var nearTerm = days.Take(2).ToList();
        var threeDay = days.Take(3).ToList();

        var rainImminent = nearTerm.Any(d => d.PrecipitationProbabilityPercent >= 50 || d.PrecipitationMm >= 2.0m);
        var rainWithinThreeDays = threeDay.Any(d => d.PrecipitationProbabilityPercent >= 50 || d.PrecipitationMm >= 2.0m);

        if (rainImminent)
        {
            if (field.CanExitDuringRain == false ||
                field.WetWeatherAccess == WetWeatherAccess.InaccessibleWhenWet ||
                field.RoadAccessType == RoadAccessType.Rough4x4Only)
            {
                return (FieldWeatherAdvisoryLevel.HighRainOrMudTrapRisk, "RAIN_EXIT_OR_MUD_RISK");
            }

            if (field.WetWeatherAccess == WetWeatherAccess.NeedsDryingAfterRain)
            {
                return (FieldWeatherAdvisoryLevel.CautionWetAccess, "WAIT_TO_DRY_AFTER_RAIN");
            }

            return (FieldWeatherAdvisoryLevel.CautionWetAccess, "RAIN_EXPECTED_ALL_WEATHER_ACCESS");
        }

        if (rainWithinThreeDays && field.WetWeatherAccess is WetWeatherAccess.NeedsDryingAfterRain or WetWeatherAccess.InaccessibleWhenWet)
        {
            return (FieldWeatherAdvisoryLevel.CautionWetAccess, "UPCOMING_RAIN_PLAN_AHEAD");
        }

        return (FieldWeatherAdvisoryLevel.Favorable, "CLEAR_FOR_FIELD_WORK");
    }
}
