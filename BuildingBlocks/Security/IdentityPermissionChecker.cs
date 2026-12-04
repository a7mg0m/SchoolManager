using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks
{
    /// <summary>
    /// Asks the Identity service (GET api/group-permission/my-menu, through the gateway) for the menu of the user who
    /// sent the request, with their own token: the same answer the admin site's appCan uses. Not cached, so a changed
    /// permission applies to the next request. Anything unclear is refused.
    /// </summary>
    public class IdentityPermissionChecker(HttpClient httpClient) : IPermissionChecker
    {
        private sealed record MenuItem(string? Route, bool CanView, bool CanAdd, bool CanEdit, bool CanDelete, List<MenuItem>? Children);
        private sealed record Menu(List<MenuItem>? MenuItems);
        private sealed record MenuResponse(Menu? Data);

        public async Task<PermissionResult> CheckAsync(
            string authorization, PermissionAction action, IReadOnlyCollection<string> routes, CancellationToken cancellationToken = default)
        {
            if (!AuthenticationHeaderValue.TryParse(authorization, out var header))
                return PermissionResult.NotSignedIn;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "api/group-permission/my-menu");
                request.Headers.Authorization = header;

                using var response = await httpClient.SendAsync(request, cancellationToken);
                if ((int)response.StatusCode == 401) return PermissionResult.NotSignedIn;
                if ((int)response.StatusCode == 403) return PermissionResult.Denied;
                if (!response.IsSuccessStatusCode) return PermissionResult.Unavailable;

                var body = await response.Content.ReadFromJsonAsync<MenuResponse>(cancellationToken);
                if (body?.Data is null) return PermissionResult.Unavailable;

                var wanted = routes.Select(Normalize).ToHashSet();
                return Allows(body.Data.MenuItems, wanted, action) ? PermissionResult.Allowed : PermissionResult.Denied;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested
                && ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
            {
                return PermissionResult.Unavailable;
            }
        }

        private static bool Allows(List<MenuItem>? items, HashSet<string> routes, PermissionAction action) =>
            items is not null && items.Any(i =>
                (!string.IsNullOrWhiteSpace(i.Route) && routes.Contains(Normalize(i.Route)) && Has(i, action))
                || Allows(i.Children, routes, action));

        private static bool Has(MenuItem item, PermissionAction action) => action switch
        {
            PermissionAction.View => item.CanView,
            PermissionAction.Add => item.CanAdd,
            PermissionAction.Edit => item.CanEdit,
            PermissionAction.Delete => item.CanDelete,
            _ => false
        };

        /// <summary>"Management/Students/" -> "/management/students" (as the admin site does)</summary>
        private static string Normalize(string route) => "/" + route.Trim().Trim('/').ToLowerInvariant();
    }

    public static class PermissionServiceCollectionExtensions
    {
        /// <summary>Employee permissions for [RequirePermission], read from the Identity service (IdentityService:BaseUrl, the gateway)</summary>
        public static IServiceCollection AddIdentityPermissionChecker(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddHttpClient<IPermissionChecker, IdentityPermissionChecker>(client =>
            {
                client.BaseAddress = new Uri(configuration["IdentityService:BaseUrl"] ?? "http://localhost:53607/");
                client.Timeout = TimeSpan.FromSeconds(10);
            });
            return services;
        }
    }
}
