using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WorkLens.Application.Authentication;

namespace WorkLens.Api.Authentication;

/// <summary>Issues short-lived HMAC-SHA256 JWT access tokens containing identity and session claims only.</summary>
public sealed class JwtAccessTokenGenerator(
    IOptions<JwtOptions> options,
    TimeProvider timeProvider) : IAccessTokenGenerator
{
    public int AccessTokenLifetimeSeconds => options.Value.AccessTokenMinutes * 60;

    public string GenerateAccessToken(AccessTokenClaims claims)
    {
        var jwt = options.Value;
        var keyBytes = Convert.FromBase64String(jwt.SigningKey);
        var key = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var tokenClaims = new List<Claim>
        {
            new(AuthConstants.SubjectClaim, claims.EmployeeId.ToString("D")),
            new(AuthConstants.SessionFamilyClaim, claims.SessionFamilyId.ToString("D")),
            new(AuthConstants.PermissionVersionClaim, claims.PermissionVersion.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString("D")),
        };

        if (claims.MustChangePassword)
        {
            tokenClaims.Add(new Claim(AuthConstants.MustChangeCredentialsClaim, "true"));
        }

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: tokenClaims,
            notBefore: nowUtc,
            expires: nowUtc.AddSeconds(AccessTokenLifetimeSeconds),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
