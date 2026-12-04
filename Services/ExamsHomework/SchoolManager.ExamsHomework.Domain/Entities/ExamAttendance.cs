using BuildingBlocks;

namespace SchoolManager.ExamsHomework.Domain
{
    /// <summary>A student's attendance (حضور وانصراف) at a Midterm / Final exam, in their committee: one per exam and student</summary>
    public sealed class ExamAttendance : BaseEntity
    {
        public const int MaxNotesLength = 500;

        public Guid ExamId { get; private set; }
        public Guid CommitteeId { get; private set; }
        public Guid StudentId { get; private set; }
        public ExamAttendanceStatus Status { get; private set; }
        public TimeOnly? CheckInTime { get; private set; }
        public TimeOnly? CheckOutTime { get; private set; }
        public string? Notes { get; private set; }
        public AttendanceRecorderType RecordedByType { get; private set; }
        public Guid RecordedById { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        private ExamAttendance() { }

        public ExamAttendance(Guid examId, Guid studentId)
        {
            ExamId = examId;
            StudentId = studentId;
        }

        /// <summary>
        /// Records (or corrects) the attendance. Absent / Excused: no times. Check-out needs a check-in and must be
        /// after it.
        /// </summary>
        public void Record(Guid committeeId, ExamAttendanceStatus status, TimeOnly? checkIn, TimeOnly? checkOut, string? notes,
            AttendanceRecorderType byType, Guid byId, AuditInfo auditInfo)
        {
            if (!Enum.IsDefined(status)) throw new DomainRuleException("AttendanceStatusInvalid");
            if (!Enum.IsDefined(byType)) throw new DomainRuleException("RecorderInvalid");
            if (status is ExamAttendanceStatus.Absent or ExamAttendanceStatus.Excused)
            {
                if (checkIn is not null || checkOut is not null) throw new DomainRuleException("AbsentHasTimes");
            }
            else
            {
                if (checkOut is not null && checkIn is null) throw new DomainRuleException("CheckInRequired");
                if (checkIn is TimeOnly start && checkOut is TimeOnly end && end <= start) throw new DomainRuleException("CheckOutBeforeCheckIn");
            }
            var text = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (text?.Length > MaxNotesLength) throw new DomainRuleException("NotesTooLong");

            CommitteeId = committeeId;
            Status = status;
            CheckInTime = checkIn;
            CheckOutTime = checkOut;
            Notes = text;
            RecordedByType = byType;
            RecordedById = byId;
            AuditInfo = auditInfo;
        }
    }
}
