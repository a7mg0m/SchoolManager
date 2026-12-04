using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks
{
    /// <summary>
    /// A short-lived token for a service's own requests to another service (no user): signed with the shared Jwt
    /// settings, sub = empty, "svc" = the service's name, no parent / teacher / driver / role claim.
    /// Accepted only where a service may call (see <see cref="StaffOrServiceAttribute"/>).
    /// </summary>
    public static class ServiceToken
    {
        public const string ClaimType = "svc";

        public static string Create(IConfiguration configuration, string service, TimeSpan? lifetime = null)
        {
            var jwt = configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"] ?? string.Empty));
            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, Guid.Empty.ToString()), new Claim(ClaimType, service) },
                expires: DateTime.UtcNow.Add(lifetime ?? TimeSpan.FromMinutes(2)),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
