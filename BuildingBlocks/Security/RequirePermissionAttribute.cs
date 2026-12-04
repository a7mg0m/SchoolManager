using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks
{
    /// <summary>
    /// Only school staff whose group may do the action on the page (menu route) may call it:
    /// 401 without a valid login, 403 for parents / teachers / drivers and for staff without the permission,
    /// 503 when the permissions cannot be read. The service must register an <see cref="IPermissionChecker"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RequirePermissionAttribute(string route, PermissionAction action) : Attribute, IAsyncAuthorizationFilter
    {
        public string Route { get; } = route;
        public PermissionAction Action { get; } = action;

        /// <summary>Another page: the same action on it is enough too</summary>
        public string? OrRoute { get; set; }

        /// <summary>Another action on the same page(s) that is enough too (e.g. Add or Edit)</summary>
        public PermissionAction OrAction { get; set; } = PermissionAction.None;

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            // Refused by an earlier filter
            if (context.Result is not null) return;

            var http = context.HttpContext;
            var user = http.RequestServices.GetRequiredService<ICurrentUserService>();
            if (!user.IsAuthenticated)
            {
                context.Result = Refuse(StatusCodes.Status401Unauthorized, "Unauthorized");
                return;
            }
            if (!user.IsStaff)
            {
                context.Result = Refuse(StatusCodes.Status403Forbidden, "StaffOnly");
                return;
            }

            var routes = OrRoute is null ? new[] { Route } : new[] { Route, OrRoute };
            var checker = http.RequestServices.GetRequiredService<IPermissionChecker>();
            var authorization = http.Request.Headers.Authorization.ToString();
            var result = await checker.CheckAsync(authorization, Action, routes, http.RequestAborted);
            if (result == PermissionResult.Denied && OrAction != PermissionAction.None)
                result = await checker.CheckAsync(authorization, OrAction, routes, http.RequestAborted);

            context.Result = result switch
            {
                PermissionResult.Allowed => null,
                PermissionResult.Denied => Refuse(StatusCodes.Status403Forbidden, "PermissionDenied"),
                PermissionResult.NotSignedIn => Refuse(StatusCodes.Status401Unauthorized, "Unauthorized"),
                _ => Refuse(StatusCodes.Status503ServiceUnavailable, "PermissionCheckUnavailable")
            };
        }

        private static ObjectResult Refuse(int status, string key) => new(new ApiResponse(status, key)) { StatusCode = status };
    }
}
