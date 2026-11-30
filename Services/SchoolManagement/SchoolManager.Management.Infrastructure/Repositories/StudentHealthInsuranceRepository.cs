using Microsoft.EntityFrameworkCore;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class StudentHealthInsuranceRepository : BaseRepository<StudentHealthInsurance>, IStudentHealthInsuranceRepository
    {
        public StudentHealthInsuranceRepository(ManagementDbContext context) : base(context)
        {
        }

        public Task<StudentHealthInsurance?> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default)
            => _dbSet.Include(x => x.Years).FirstOrDefaultAsync(x => x.StudentId == studentId, cancellationToken);

        public Task<StudentHealthInsurance?> GetDetailsByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default)
            => _dbSet.AsNoTracking()
                .Include(x => x.Years).ThenInclude(y => y.AcademicYear)
                .FirstOrDefaultAsync(x => x.StudentId == studentId, cancellationToken);

        public Task<bool> IsNumberUsedAsync(string insuranceNumber, Guid exceptStudentId, CancellationToken cancellationToken = default)
            => _dbSet.AnyAsync(x => x.InsuranceNumber == insuranceNumber && x.StudentId != exceptStudentId, cancellationToken);
    }
}
