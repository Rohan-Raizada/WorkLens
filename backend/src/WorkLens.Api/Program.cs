using WorkLens.Api;
using WorkLens.Api.Errors;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWorkLensErrorHandling(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseWorkLensErrorHandling();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks(ApiRoutes.HealthLive);

await app.RunAsync();

/// <summary>Entry point marker so integration tests can start the app with WebApplicationFactory.</summary>
#pragma warning disable S1118 // WebApplicationFactory needs a non-static Program type
public partial class Program;
#pragma warning restore S1118
