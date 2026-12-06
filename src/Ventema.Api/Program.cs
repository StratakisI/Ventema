using Asp.Versioning;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Ventema.Api.Extensions;
using Ventema.Api.Middleware;
using Ventema.Application;
using Ventema.Infrastructure;
using Ventema.Infrastructure.Identity;
using Ventema.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddVentemaObservability();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddHealthChecks();

builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

builder.Services.AddOpenApi("v1");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("VentemaWeb", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Configuration.GetValue("Database:AutoMigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("StartupMigrations");

    var identityDb = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
    var pendingIdentity = (await identityDb.Database.GetPendingMigrationsAsync()).ToList();
    if (pendingIdentity.Count > 0)
    {
        logger.LogInformation("Applying {Count} pending Identity migrations: {Migrations}",
            pendingIdentity.Count, string.Join(", ", pendingIdentity));
        await identityDb.Database.MigrateAsync();
    }

    var appDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var pendingApp = (await appDb.Database.GetPendingMigrationsAsync()).ToList();
    if (pendingApp.Count > 0)
    {
        logger.LogInformation("Applying {Count} pending Domain migrations: {Migrations}",
            pendingApp.Count, string.Join(", ", pendingApp));
        await appDb.Database.MigrateAsync();
    }
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Ventema API v1");
    });
}

app.UseCors("VentemaWeb");
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
