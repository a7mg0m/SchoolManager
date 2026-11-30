using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    /// <summary>Insurance card details of the school (null when there is no school info yet)</summary>
    public record GetSchoolCardDetailsQuery() : ICommand<SchoolCardDetailsDto?>;
}
