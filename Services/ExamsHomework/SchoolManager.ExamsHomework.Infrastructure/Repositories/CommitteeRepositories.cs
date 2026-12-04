using Microsoft.EntityFrameworkCore;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    public class ExamCommitteeRepository(ExamsHomeworkDbContext context) : BaseRepository<ExamCommittee>(context), IExamCommitteeRepository
    {
        public Task<List<ExamCommittee>> GetByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default)
            => _dbSet.AsNoTracking().Where(x => x.AcademicYearId == academicYearId).OrderBy(x => x.CommitteeNumber).ToListAsync(cancellationToken);

        public Task<bool> IsNumberUsedAsync(Guid academicYearId, int committeeNumber, Guid? exceptId, CancellationToken cancellationToken = default)
            => _dbSet.AnyAsync(x => x.AcademicYearId == academicYearId && x.CommitteeNumber == committeeNumber && x.Id != exceptId, cancellationToken);

        public async Task<bool> IsInUseAsync(Guid committeeId, CancellationToken cancellationToken = default)
            => await _context.ExamCommitteeProctors.AnyAsync(x => x.CommitteeId == committeeId, cancellationToken)
               || await _context.ExamAttendances.AnyAsync(x => x.CommitteeId == committeeId, cancellationToken);
    }

    public class CommitteeStudentRepository(ExamsHomeworkDbContext context) : BaseRepository<CommitteeStudent>(context), ICommitteeStudentRepository
    {
        public Task<List<CommitteeStudent>> GetByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default)
            => _dbSet.Where(x => x.AcademicYearId == academicYearId).ToListAsync(cancellationToken);

        public Task<List<CommitteeStudent>> GetByCommitteeAsync(Guid committeeId, CancellationToken cancellationToken = default)
            => _dbSet.Where(x => x.CommitteeId == committeeId).ToListAsync(cancellationToken);

        public async Task<(CommitteeStudent Row, ExamCommittee Committee)?> GetForStudentAsync(Guid academicYearId, Guid studentId, CancellationToken cancellationToken = default)
        {
            var found = await (from row in _dbSet.AsNoTracking()
                               join committee in _context.ExamCommittees.AsNoTracking() on row.CommitteeId equals committee.Id
                               where row.AcademicYearId == academicYearId && row.StudentId == studentId
                               select new { row, committee }).FirstOrDefaultAsync(cancellationToken);
            return found is null ? null : (found.row, found.committee);
        }

        public async Task<Dictionary<Guid, (int Students, int Seated)>> CountByCommitteeAsync(Guid academicYearId, CancellationToken cancellationToken = default)
            => (await _dbSet.AsNoTracking()
                    .Where(x => x.AcademicYearId == academicYearId)
                    .GroupBy(x => x.CommitteeId)
                    .Select(g => new { g.Key, Students = g.Count(), Seated = g.Count(x => x.SeatNumber != null) })
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.Key, x => (x.Students, x.Seated));

        public async Task AssignSeatsAsync(IReadOnlyList<(CommitteeStudent Row, int? Seat)> changes, Guid userId, CancellationToken cancellationToken = default)
        {
            if (changes.Count == 0) return;
            var now = DateTime.Now;
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            foreach (var (row, _) in changes)
                row.SetSeat(null, row.AuditInfo.Updated(now, userId));
            await _context.SaveChangesAsync(cancellationToken);
            foreach (var (row, seat) in changes)
                if (seat is not null) row.SetSeat(seat, row.AuditInfo.Updated(now, userId));
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }

    public class ExamCommitteeProctorRepository(ExamsHomeworkDbContext context) : BaseRepository<ExamCommitteeProctor>(context), IExamCommitteeProctorRepository
    {
        public Task<List<ExamCommitteeProctor>> GetByExamAsync(Guid examId, CancellationToken cancellationToken = default)
            => _dbSet.AsNoTracking().Include(x => x.Committee).Where(x => x.ExamId == examId).ToListAsync(cancellationToken);

        public Task<List<ExamCommitteeProctor>> GetForPersonAsync(ProctorType type, Guid proctorId, DateOnly? examDate, CancellationToken cancellationToken = default)
            => _dbSet.AsNoTracking()
                .Include(x => x.Exam)
                .Include(x => x.Committee)
                .Where(x => x.ProctorType == type && x.ProctorId == proctorId && (examDate == null || x.Exam!.ExamDate == examDate))
                .ToListAsync(cancellationToken);

        public Task<bool> IsAssignedAsync(Guid examId, Guid committeeId, ProctorType type, Guid proctorId, CancellationToken cancellationToken = default)
            => _dbSet.AnyAsync(x => x.ExamId == examId && x.CommitteeId == committeeId && x.ProctorType == type && x.ProctorId == proctorId, cancellationToken);
    }

    public class ExamAttendanceRepository(ExamsHomeworkDbContext context) : BaseRepository<ExamAttendance>(context), IExamAttendanceRepository
    {
        public Task<List<ExamAttendance>> GetByExamAsync(Guid examId, Guid? committeeId = null, CancellationToken cancellationToken = default)
            => _dbSet.Where(x => x.ExamId == examId && (committeeId == null || x.CommitteeId == committeeId)).ToListAsync(cancellationToken);
    }
}
