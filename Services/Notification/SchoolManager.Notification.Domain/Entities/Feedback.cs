using BuildingBlocks;

namespace SchoolManager.Notification.Domain
{
    /// <summary>Complaint or suggestion</summary>
    public enum FeedbackType
    {
        Complaint = 1,  // شكوى
        Suggestion = 2  // اقتراح
    }

    /// <summary>Where the school is with it</summary>
    public enum FeedbackStatus
    {
        New = 1,        // جديدة
        InProgress = 2, // قيد المتابعة
        Resolved = 3,   // تم الحل
        Closed = 4      // مغلقة
    }

    /// <summary>Who sent it (which app)</summary>
    public enum FeedbackSenderType
    {
        Parent = 1,
        Teacher = 2,
        Driver = 3,
        /// <summary>A student with their own login (parent app)</summary>
        Student = 4
    }

    /// <summary>
    /// A complaint or suggestion sent from the parent, teacher or driver app, answered by the school in the admin area.
    /// The sender is the parent / teacher / bus of the login token; a parent may say which child it is about.
    /// </summary>
    public sealed class Feedback : BaseEntity
    {
        public const int MaxSubjectLength = 200;
        public const int MaxMessageLength = 2000;
        public const int MaxReplyLength = 2000;
        public const int MaxNameLength = 200;

        public FeedbackType Type { get; private set; }
        public string Subject { get; private set; } = string.Empty;
        public string Message { get; private set; } = string.Empty;

        public FeedbackSenderType SenderType { get; private set; }
        /// <summary>The parent id, the teacher id or the bus id</summary>
        public Guid SenderId { get; private set; }
        /// <summary>The sender's login (Identity user)</summary>
        public Guid SenderUserId { get; private set; }
        public string SenderName { get; private set; } = string.Empty;

        /// <summary>Parent app: the child it is about (optional)</summary>
        public Guid? StudentId { get; private set; }
        public string? StudentName { get; private set; }

        /// <summary>The academic year chosen in the app when it was sent (the reply notification is listed in it)</summary>
        public Guid? AcademicYearId { get; private set; }

        public FeedbackStatus Status { get; private set; } = FeedbackStatus.New;
        public string? Reply { get; private set; }
        public DateTime? RepliedAt { get; private set; }
        public Guid? RepliedBy { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        private Feedback() { }

        public Feedback(FeedbackType type, string subject, string message, FeedbackSenderType senderType, Guid senderId, Guid senderUserId,
            string senderName, Guid? studentId, string? studentName, Guid? academicYearId, AuditInfo auditInfo)
        {
            if (!Enum.IsDefined(type)) throw new ArgumentException("FeedbackTypeInvalid", nameof(type));
            if (string.IsNullOrWhiteSpace(subject)) throw new ArgumentException("SubjectRequired", nameof(subject));
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("MessageRequired", nameof(message));
            if (senderId == Guid.Empty) throw new ArgumentException("SenderRequired", nameof(senderId));

            Type = type;
            Subject = Cut(subject, MaxSubjectLength)!;
            Message = Cut(message, MaxMessageLength)!;
            SenderType = senderType;
            SenderId = senderId;
            SenderUserId = senderUserId;
            SenderName = Cut(senderName, MaxNameLength) ?? string.Empty;
            StudentId = studentId == Guid.Empty ? null : studentId;
            StudentName = StudentId is null ? null : Cut(studentName, MaxNameLength);
            AcademicYearId = academicYearId == Guid.Empty ? null : academicYearId;
            AuditInfo = auditInfo;
        }

        /// <summary>The school's answer and / or a new status; returns true when the reply text changed</summary>
        public bool Answer(string? reply, FeedbackStatus status, Guid userId)
        {
            if (!Enum.IsDefined(status)) throw new ArgumentException("FeedbackStatusInvalid", nameof(status));
            var text = Cut(reply, MaxReplyLength);
            var replyChanged = text is not null && text != Reply;
            if (replyChanged)
            {
                Reply = text;
                RepliedAt = DateTime.Now;
                RepliedBy = userId;
            }
            Status = status;
            AuditInfo = new AuditInfo(AuditInfo.CreatedOn, AuditInfo.CreatedBy, DateTime.Now, userId);
            return replyChanged;
        }

        private static string? Cut(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var t = value.Trim();
            return t.Length > max ? t[..max] : t;
        }
    }
}
