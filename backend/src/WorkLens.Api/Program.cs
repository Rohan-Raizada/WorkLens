using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using WorkLens.Api;
using WorkLens.Api.Authentication;
using WorkLens.Api.Configuration;
using WorkLens.Api.Errors;
using WorkLens.Api.RateLimiting;
using WorkLens.Api.Security;
using WorkLens.Domain.Common;
using WorkLens.Infrastructure;

DotEnvLoader.LoadIfPresent();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();
builder.Services.AddWorkLensInfrastructure(builder.Configuration);
builder.Services.AddWorkLensAuthentication(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddWorkLensErrorHandling(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddWorkLensRateLimiting();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();

app.UseSecurityHeaders();
app.UseWorkLensErrorHandling();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapHealthChecks(ApiRoutes.HealthLive, new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks(ApiRoutes.HealthReady, new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

await app.PrepareDevelopmentDatabaseAsync();
await app.RunAsync();

/// <summary>Entry point marker so integration tests can start the app with WebApplicationFactory.</summary>
#pragma warning disable S1118 // WebApplicationFactory needs a non-static Program type
public partial class Program;
#pragma warning restore S1118
