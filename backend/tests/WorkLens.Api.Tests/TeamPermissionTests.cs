using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WorkLens.Application.Authentication;
using WorkLens.Application.Teams;
using WorkLens.Domain.Constants;

namespace WorkLens.Api.Tests;

public class TeamPermissionTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    [Trait("Scenario", "EMP-S73")]
    public async Task Teams_GivenOnlyViewPermission_CanBeReadButNotCreated()
    {
        await using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Auth:Jwt:SigningKey", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IPermissionLookup>(new ViewerLookup());
                services.AddSingleton<ITeamService>(new NoTeams());
            });
        });
        using var client = app.CreateClient();
        var token = app.Services.GetRequiredService<IAccessTokenGenerator>().GenerateAccessToken(new AccessTokenClaims
        {
            EmployeeId = Guid.CreateVersion7(),
            SessionFamilyId = Guid.CreateVersion7(),
            PermissionVersion = 1,
            MustChangePassword = false,
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var teams = new Uri("/api/v1/teams", UriKind.Relative);

        using var read = await client.GetAsync(teams);
        using var write = await client.PostAsJsonAsync(teams, new TeamInput("Core", null, null, null));

        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private sealed class ViewerLookup : IPermissionLookup
    {
        public Task<EmployeeAccessSnapshot?> GetAccessSnapshotAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
            Task.FromResult<EmployeeAccessSnapshot?>(new EmployeeAccessSnapshot
            {
                IsActive = true,
                PermissionVersion = 1,
                Permissions = new HashSet<string>(StringComparer.Ordinal) { PermissionCatalog.EmployeesView },
            });

        public void InvalidateEmployee(Guid employeeId)
        {
            // Nothing is cached here.
        }
    }

    /// <summary>Lists nothing, and fails the test if a write ever reaches it.</summary>
    private sealed class NoTeams : ITeamService
    {
        public Task<IReadOnlyList<TeamSummary>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TeamSummary>>([]);

        public Task<TeamSummary> GetAsync(Guid teamId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<TeamSummary> CreateAsync(TeamInput input, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<TeamSummary> UpdateAsync(Guid teamId, string version, TeamInput input, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
