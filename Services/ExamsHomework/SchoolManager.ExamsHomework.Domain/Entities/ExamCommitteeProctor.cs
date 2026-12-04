using BuildingBlocks;

namespace SchoolManager.ExamsHomework.Domain
{
    /// <summary>
    /// A proctor (رئيس لجنة / ملاحظ) of a committee for one exam: a teacher or an employee. The same person once per
    /// committee and exam, and never in two committees at overlapping times.
    /// </summary>
    public sealed class ExamCommitteeProctor : BaseEntity
    {
        public const int MaxNameLength = 200;

        public Guid ExamId { get; private set; }
        public Guid CommitteeId { get; private set; }
        public ProctorType ProctorType { get; private set; }

        /// <summary>A Teacher id or an Employee id, by ProctorType</summary>
        public Guid ProctorId { get; private set; }

        /// <summary>The name when assigned (shown without asking the other services)</summary>
        public string ProctorName { get; private set; } = string.Empty;

        public ProctorRole Role { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        // Navigation
        public Exam? Exam { get; private set; }
        public ExamCommittee? Committee { get; private set; }

        private ExamCommitteeProctor() { }

        public ExamCommitteeProctor(Exam exam, ExamCommittee committee, ProctorType proctorType, Guid proctorId, string proctorName,
            ProctorRole role, AuditInfo auditInfo)
        {
            if (!exam.HasCommittees) throw new DomainRuleException("ExamHasNoCommittees");
            if (committee.AcademicYearId != exam.AcademicYearId) throw new DomainRuleException("CommitteeNotInExamYear");
            if (!Enum.IsDefined(proctorType)) throw new DomainRuleException("ProctorTypeInvalid");
            if (!Enum.IsDefined(role)) throw new DomainRuleException("ProctorRoleInvalid");
            if (proctorId == Guid.Empty) throw new DomainRuleException("ProctorRequired");
            var name = proctorName?.Trim() ?? string.Empty;

            ExamId = exam.Id;
            CommitteeId = committee.Id;
            ProctorType = proctorType;
            ProctorId = proctorId;
            ProctorName = name.Length > MaxNameLength ? name[..MaxNameLength] : name;
            Role = role;
            AuditInfo = auditInfo;
        }

        public bool IsPerson(ProctorType type, Guid id) => ProctorType == type && ProctorId == id;

        /// <summary>
        /// Whether supervising this committee of this exam clashes with another of the person's assignments: another
        /// committee at an overlapping time on the same day (two exams in the same committee at once are fine).
        /// </summary>
        public static bool Clashes(Exam exam, Guid committeeId, Exam otherExam, Guid otherCommitteeId) =>
            otherCommitteeId != committeeId && exam.OverlapsWith(otherExam);
    }
}
