using BuildingBlocks;

namespace SchoolManager.ExamsHomework.Domain
{
    public interface IExamCommitteeRepository : IRepository<ExamCommittee>
    {
        /// <summary>The year's committees by number (read-only)</summary>
        Task<List<ExamCommittee>> GetByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default);

        Task<bool> IsNumberUsedAsync(Guid academicYearId, int committeeNumber, Guid? exceptId, CancellationToken cancellationToken = default);

        /// <summary>Whether proctors or attendance refer to the committee</summary>
        Task<bool> IsInUseAsync(Guid committeeId, CancellationToken cancellationToken = default);
    }

    public interface ICommitteeStudentRepository : IRepository<CommitteeStudent>
    {
        /// <summary>Every committee student of the year (tracked)</summary>
        Task<List<CommitteeStudent>> GetByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default);

        /// <summary>The committee's students (tracked)</summary>
        Task<List<CommitteeStudent>> GetByCommitteeAsync(Guid committeeId, CancellationToken cancellationToken = default);

        /// <summary>The student's committee row in the year, with its committee (read-only)</summary>
        Task<(CommitteeStudent Row, ExamCommittee Committee)?> GetForStudentAsync(Guid academicYearId, Guid studentId, CancellationToken cancellationToken = default);

        /// <summary>Students and students with a seat number, by committee</summary>
        Task<Dictionary<Guid, (int Students, int Seated)>> CountByCommitteeAsync(Guid academicYearId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Sets seat numbers in one transaction: first clears the changed rows, then sets the new numbers, so numbers
        /// can be swapped without breaking the unique index in between.
        /// </summary>
        Task AssignSeatsAsync(IReadOnlyList<(CommitteeStudent Row, int? Seat)> changes, Guid userId, CancellationToken cancellationToken = default);
    }

    public interface IExamCommitteeProctorRepository : IRepository<ExamCommitteeProctor>
    {
        /// <summary>An exam's proctors (read-only)</summary>
        Task<List<ExamCommitteeProctor>> GetByExamAsync(Guid examId, CancellationToken cancellationToken = default);

        /// <summary>The person's assignments with their exam and committee (read-only); of one day when given</summary>
        Task<List<ExamCommitteeProctor>> GetForPersonAsync(ProctorType type, Guid proctorId, DateOnly? examDate, CancellationToken cancellationToken = default);

        Task<bool> IsAssignedAsync(Guid examId, Guid committeeId, ProctorType type, Guid proctorId, CancellationToken cancellationToken = default);
    }

    public interface IExamAttendanceRepository : IRepository<ExamAttendance>
    {
        /// <summary>An exam's attendance (tracked); of one committee when given</summary>
        Task<List<ExamAttendance>> GetByExamAsync(Guid examId, Guid? committeeId = null, CancellationToken cancellationToken = default);
    }
}
