using BuildingBlocks;

namespace SchoolManager.ExamsHomework.Domain
{
    /// <summary>
    /// A student in an exam committee for an academic year, with their seat number (رقم الجلوس). One committee per
    /// student and year; a seat number is unique in the year. StageId / GradeId: where the student studied when added.
    /// </summary>
    public sealed class CommitteeStudent : BaseEntity
    {
        public Guid CommitteeId { get; private set; }
        public Guid AcademicYearId { get; private set; }
        public Guid StudentId { get; private set; }
        public Guid StageId { get; private set; }
        public Guid GradeId { get; private set; }

        /// <summary>Null until it is given (by hand or generated)</summary>
        public int? SeatNumber { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        private CommitteeStudent() { }

        public CommitteeStudent(ExamCommittee committee, Guid studentId, Guid stageId, Guid gradeId, AuditInfo auditInfo)
        {
            if (studentId == Guid.Empty) throw new DomainRuleException("StudentRequired");
            if (!committee.Accepts(stageId, gradeId)) throw new DomainRuleException("StudentNotInCommitteeGrade");
            CommitteeId = committee.Id;
            AcademicYearId = committee.AcademicYearId;
            StudentId = studentId;
            StageId = stageId;
            GradeId = gradeId;
            AuditInfo = auditInfo;
        }

        public void SetSeat(int? seatNumber, AuditInfo auditInfo)
        {
            if (seatNumber is <= 0) throw new DomainRuleException("SeatNumberInvalid");
            SeatNumber = seatNumber;
            AuditInfo = auditInfo;
        }
    }
}
