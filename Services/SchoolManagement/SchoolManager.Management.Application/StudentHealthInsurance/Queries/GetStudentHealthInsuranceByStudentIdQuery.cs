using BuildingBlocks.CQRS;

namespace SchoolManager.Management.Application
{
    /// <summary>Null when the student has no insurance data; StudentHealthInsuranceException when there is no such student</summary>
    public record GetStudentHealthInsuranceByStudentIdQuery(Guid StudentId) : ICommand<StudentHealthInsuranceDto?>;
}
