using Microsoft.EntityFrameworkCore;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class TeacherDocumentRepository : BaseRepository<TeacherDocument>, ITeacherDocumentRepository
    {
        public TeacherDocumentRepository(ManagementDbContext context) : base(context)
        {
        }

        public Task<List<TeacherDocument>> GetByTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default)
            => _dbSet.Where(x => x.TeacherId == teacherId).ToListAsync(cancellationToken);
    }
}
