using WorkLens.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks(ApiRoutes.HealthLive);

await app.RunAsync();

/// <summary>Entry point marker so integration tests can start the app with WebApplicationFactory.</summary>
#pragma warning disable S1118 // WebApplicationFactory needs a non-static Program type
public partial class Program;
#pragma warning restore S1118
