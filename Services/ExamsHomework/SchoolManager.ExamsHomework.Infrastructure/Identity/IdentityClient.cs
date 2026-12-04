using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolManager.ExamsHomework.Application;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    /// <summary>Employees from the Identity service (through the gateway), asked with the logged-in staff member's token</summary>
    public class IdentityClient(HttpClient httpClient) : IIdentityClient
    {
        private sealed record EmployeeItem(Guid Id, string? FullNameAr, string? FullNameEn, bool IsActive);
        private sealed record ApiResponse<T>(T? Data);

        public async Task<IReadOnlyList<PersonOption>?> GetEmployeesAsync(string authorization, CancellationToken cancellationToken = default)
        {
            if (!AuthenticationHeaderValue.TryParse(authorization, out var header)) return Array.Empty<PersonOption>();
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "api/employee/get-all");
                request.Headers.Authorization = header;
                using var response = await httpClient.SendAsync(request, cancellationToken);
                if ((int)response.StatusCode is 401 or 403) return Array.Empty<PersonOption>();
                if (!response.IsSuccessStatusCode) return null;
                var employees = (await response.Content.ReadFromJsonAsync<ApiResponse<List<EmployeeItem>>>(cancellationToken))?.Data ?? new();
                return employees.Select(e => new PersonOption(e.Id, e.FullNameAr ?? string.Empty, e.FullNameEn ?? string.Empty, e.IsActive)).ToList();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                return null;
            }
        }
    }
}
