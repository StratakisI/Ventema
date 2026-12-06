using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ventema.Application;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Profile;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;
using Ventema.Infrastructure.Persistence;
using Xunit;

namespace Ventema.Application.UnitTests;

public class ProfileFeatureTests
{
    private sealed class FakeCurrentUserService(Guid? userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public string? Email => "producer@ventema.gr";
        public bool IsAuthenticated => userId.HasValue;
    }

    [Fact]
    public async Task UpdateMyProfileCommand_Updates_TaxRegime_And_ContainerPresets()
    {
        var userId = Guid.CreateVersion7();
        var dbName = $"ventema_test_{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(opts =>
            opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ICurrentUserService>(_ => new FakeCurrentUserService(userId));

        await using var provider = services.BuildServiceProvider();

        using (var seedScope = provider.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile
            {
                Id = userId,
                Email = "producer@ventema.gr",
                DisplayName = "Γιώργος",
                PreferredLanguage = "el"
            });
            await db.SaveChangesAsync();
        }

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var updated = await mediator.Send(new UpdateMyProfileCommand(
            DisplayName: "Γιώργος Παπαδάκης",
            PreferredLanguage: "el",
            TaxRegime: ProducerTaxRegime.StandardRegime,
            DefaultVatRate: 13m,
            DefaultSackWeightKg: 48m,
            DefaultCrateWeightKg: 24m));

        Assert.Equal(userId, updated.Id);
        Assert.Equal("Γιώργος Παπαδάκης", updated.DisplayName);
        Assert.Equal(ProducerTaxRegime.StandardRegime, updated.TaxRegime);
        Assert.Equal(13m, updated.SuggestedVatRate);
        Assert.Equal(48m, updated.DefaultSackWeightKg);
        Assert.Equal(24m, updated.DefaultCrateWeightKg);
    }

    [Fact]
    public async Task UpdateMyProfileCommand_Throws_ValidationException_On_InvalidLanguage()
    {
        var userId = Guid.CreateVersion7();

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(opts =>
            opts.UseInMemoryDatabase($"ventema_val_{Guid.NewGuid():N}"));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ICurrentUserService>(_ => new FakeCurrentUserService(userId));

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<ValidationException>(() =>
            mediator.Send(new UpdateMyProfileCommand(
                DisplayName: "Test",
                PreferredLanguage: "fr",
                TaxRegime: ProducerTaxRegime.Private,
                DefaultVatRate: 0m,
                DefaultSackWeightKg: 45m,
                DefaultCrateWeightKg: 22m)));
    }
}
