using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks
{
    /// <summary>
    /// Reads the current user from <see cref="HttpContext.User"/>, which the JWT bearer handler fills
    /// after validating the token. Unvalidated input (headers, query string, body) is never trusted.
    /// </summary>
    public sealed class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

        public Guid UserId =>
            User?.Identity?.IsAuthenticated == true &&
            Guid.TryParse(FindClaim(JwtRegisteredClaimNames.Sub, ClaimTypes.NameIdentifier), out var id)
                ? id
                : Guid.Empty;

        public string? UserName => FindClaim(JwtRegisteredClaimNames.UniqueName, ClaimTypes.Name);

        public string? Email => FindClaim(JwtRegisteredClaimNames.Email, ClaimTypes.Email);

        public bool IsAuthenticated => UserId != Guid.Empty;

        public Guid? EmployeeId => FindGuidClaim(AppClaimTypes.EmployeeId);

        public Guid? TeacherId => FindGuidClaim(AppClaimTypes.TeacherId);

        public Guid? ParentId => FindGuidClaim(AppClaimTypes.ParentId);

        public Guid? StudentId => FindGuidClaim(AppClaimTypes.StudentId);

        public Guid? BusId => FindGuidClaim(AppClaimTypes.BusId);

        public Guid? RoleId => FindGuidClaim(AppClaimTypes.RoleId);

        /// <summary>Teacher, Student, Parent, Driver (same ids as RoleIds in the Identity service)</summary>
        private static readonly HashSet<Guid> AppRoles = new()
        {
            new("00000000-0000-0000-0000-000000000003"),
            new("00000000-0000-0000-0000-000000000004"),
            new("00000000-0000-0000-0000-000000000005"),
            new("00000000-0000-0000-0000-000000000006")
        };

        public bool IsStaff =>
            RoleId is Guid role && !AppRoles.Contains(role)
            && ParentId is null && TeacherId is null && BusId is null;

        public bool IsService =>
            User?.Identity?.IsAuthenticated == true
            && !IsAuthenticated
            && !string.IsNullOrWhiteSpace(FindClaim(ServiceToken.ClaimType))
            && string.IsNullOrWhiteSpace(FindClaim(AppClaimTypes.ParentId))
            && string.IsNullOrWhiteSpace(FindClaim(AppClaimTypes.StudentId))
            && string.IsNullOrWhiteSpace(FindClaim(AppClaimTypes.TeacherId))
            && string.IsNullOrWhiteSpace(FindClaim(AppClaimTypes.BusId));

        /// <summary>Id from a custom claim, only for an authenticated user; null when missing or not a Guid.</summary>
        private Guid? FindGuidClaim(string type) =>
            IsAuthenticated && Guid.TryParse(FindClaim(type), out var id) && id != Guid.Empty
                ? id
                : null;

        /// <summary>
        /// The JWT handler may keep the short claim name ("sub") or map it to the long
        /// ClaimTypes URI, depending on MapInboundClaims, so both are checked.
        /// </summary>
        private string? FindClaim(params string[] types)
        {
            var user = User;
            if (user is null) return null;

            foreach (var type in types)
            {
                var value = user.FindFirst(type)?.Value;
                if (!string.IsNullOrWhiteSpace(value)) return value;
            }
            return null;
        }
    }
}
