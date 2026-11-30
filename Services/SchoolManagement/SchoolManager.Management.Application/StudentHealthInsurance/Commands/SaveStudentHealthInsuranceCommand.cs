using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    /// <summary>
    /// Creates the student's health insurance data, or replaces it (the number and the whole list of years).
    /// </summary>
    public record SaveStudentHealthInsuranceCommand(
        Guid StudentId,
        string? InsuranceNumber,
        List<Guid>? AcademicYearIds
    ) : ICommand<Guid>;
}
