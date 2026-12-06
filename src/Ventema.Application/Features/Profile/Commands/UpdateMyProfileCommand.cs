using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Profile;

public record UpdateMyProfileCommand(
    string DisplayName,
    string PreferredLanguage,
    ProducerTaxRegime TaxRegime,
    decimal DefaultVatRate,
    decimal DefaultSackWeightKg,
    decimal DefaultCrateWeightKg) : IRequest<UserProfileDto>;

public class UpdateMyProfileCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateMyProfileCommand, UserProfileDto>
{
    public async Task<UserProfileDto> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var profile = await dbContext.UserProfiles
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Producer profile was not found.");

        profile.DisplayName = request.DisplayName.Trim();
        profile.PreferredLanguage = request.PreferredLanguage;
        profile.TaxRegime = request.TaxRegime;
        profile.DefaultVatRate = request.DefaultVatRate;
        profile.DefaultSackWeightKg = request.DefaultSackWeightKg;
        profile.DefaultCrateWeightKg = request.DefaultCrateWeightKg;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ProfileMapper.ToDto(profile);
    }
}
