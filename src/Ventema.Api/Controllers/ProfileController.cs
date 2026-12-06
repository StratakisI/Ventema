using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Profile;
using Ventema.Domain.Enums;

namespace Ventema.Api.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/profile")]
public class ProfileController(IMediator mediator) : ControllerBase
{
    public record UpdateProfileRequest(
        string DisplayName,
        string PreferredLanguage,
        ProducerTaxRegime TaxRegime,
        decimal DefaultVatRate,
        decimal DefaultSackWeightKg,
        decimal DefaultCrateWeightKg);

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileDto>> GetMe(CancellationToken cancellationToken)
    {
        var profile = await mediator.Send(new GetMyProfileQuery(), cancellationToken);
        return Ok(profile);
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await mediator.Send(
            new UpdateMyProfileCommand(
                request.DisplayName,
                request.PreferredLanguage,
                request.TaxRegime,
                request.DefaultVatRate,
                request.DefaultSackWeightKg,
                request.DefaultCrateWeightKg),
            cancellationToken);

        return Ok(updated);
    }
}
