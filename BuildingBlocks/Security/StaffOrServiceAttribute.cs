using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks
{
    /// <summary>
    /// School staff (see <see cref="ICurrentUserService.IsStaff"/>) or another service's own request
    /// (<see cref="ICurrentUserService.IsService"/>): 401 without a valid token, 403 for everyone else.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class StaffOrServiceAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();
            if (user.IsStaff || user.IsService) return;
            context.Result = context.HttpContext.User.Identity?.IsAuthenticated == true
                ? new ObjectResult(new ApiResponse(403, "StaffOnly")) { StatusCode = StatusCodes.Status403Forbidden }
                : new UnauthorizedObjectResult(new ApiResponse(401, "Unauthorized"));
        }
    }
}
