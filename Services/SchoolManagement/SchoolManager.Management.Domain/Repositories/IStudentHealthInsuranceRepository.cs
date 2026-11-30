using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    public interface IStudentHealthInsuranceRepository : IRepository<StudentHealthInsurance>
    {
        /// <summary>With its years (tracked); null when the student has none</summary>
        Task<StudentHealthInsurance?> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default);

        /// <summary>With its years and their academic years (read-only); null when the student has none</summary>
        Task<StudentHealthInsurance?> GetDetailsByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default);

        /// <summary>Whether another student has this insurance number</summary>
        Task<bool> IsNumberUsedAsync(string insuranceNumber, Guid exceptStudentId, CancellationToken cancellationToken = default);
    }
}
