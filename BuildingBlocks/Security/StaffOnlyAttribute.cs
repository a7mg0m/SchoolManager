using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks
{
    /// <summary>
    /// Only school staff (see <see cref="ICurrentUserService.IsStaff"/>) may call the action or controller:
    /// 401 without a valid login, 403 for parents, teachers, drivers and tokens without a role.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class StaffOnlyAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();
            if (!user.IsAuthenticated)
                context.Result = new UnauthorizedObjectResult(new ApiResponse(401, "Unauthorized"));
            else if (!user.IsStaff)
                context.Result = new ObjectResult(new ApiResponse(403, "StaffOnly")) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
