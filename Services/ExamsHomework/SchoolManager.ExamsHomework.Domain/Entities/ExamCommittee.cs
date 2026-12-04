using BuildingBlocks;

namespace SchoolManager.ExamsHomework.Domain
{
    /// <summary>
    /// An exam committee (لجنة) of an academic year. Its students keep it, and their seat numbers, for every Midterm
    /// and Final exam of that year; proctors are assigned for each exam.
    /// </summary>
    public sealed class ExamCommittee : BaseEntity
    {
        public const int MaxLocationLength = 200;
        public const int MaxSchoolNameLength = 200;

        public Guid AcademicYearId { get; private set; }

        /// <summary>رقم اللجنة: unique in the academic year</summary>
        public int CommitteeNumber { get; private set; }

        /// <summary>مكان اللجنة: building, floor, room…</summary>
        public string? Location { get; private set; }

        /// <summary>Where the committee sits (this school by default; it can be another school)</summary>
        public string SchoolName { get; private set; } = string.Empty;

        /// <summary>When set, only students of this stage / grade can be added</summary>
        public Guid? StageId { get; private set; }
        public Guid? GradeId { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        private ExamCommittee() { }

        public ExamCommittee(Guid academicYearId, int committeeNumber, string? location, string schoolName,
            Guid? stageId, Guid? gradeId, AuditInfo auditInfo)
        {
            if (academicYearId == Guid.Empty) throw new DomainRuleException("AcademicYearRequired");
            AcademicYearId = academicYearId;
            Set(committeeNumber, location, schoolName, stageId, gradeId);
            AuditInfo = auditInfo;
        }

        /// <summary>The academic year does not change: the students and seat numbers belong to it</summary>
        public void Update(int committeeNumber, string? location, string schoolName, Guid? stageId, Guid? gradeId, AuditInfo auditInfo)
        {
            Set(committeeNumber, location, schoolName, stageId, gradeId);
            AuditInfo = auditInfo;
        }

        /// <summary>Whether a student of this stage and grade can be in the committee</summary>
        public bool Accepts(Guid stageId, Guid gradeId) =>
            (StageId is null || StageId == stageId) && (GradeId is null || GradeId == gradeId);

        private void Set(int committeeNumber, string? location, string schoolName, Guid? stageId, Guid? gradeId)
        {
            if (committeeNumber <= 0) throw new DomainRuleException("CommitteeNumberInvalid");
            var place = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
            if (place?.Length > MaxLocationLength) throw new DomainRuleException("LocationTooLong");
            var school = schoolName?.Trim() ?? string.Empty;
            if (school.Length == 0) throw new DomainRuleException("SchoolNameRequired");
            if (school.Length > MaxSchoolNameLength) throw new DomainRuleException("SchoolNameTooLong");

            CommitteeNumber = committeeNumber;
            Location = place;
            SchoolName = school;
            StageId = stageId == Guid.Empty ? null : stageId;
            GradeId = gradeId == Guid.Empty ? null : gradeId;
        }
    }
}
