using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    public record UpdateSchoolInfoCommand(
        Guid Id,
        string NameAr,
        string NameEn,
        string? Address,
        string? Phone,
        string? Email,
        byte[]? Logo,
        double? Latitude = null,
        double? Longitude = null,
        SchoolCardDetailsDto? CardDetails = null,
        string? Governorate = null,
        string? City = null,
        string? PrincipalName = null
    ) : ICommand<bool>;
}
