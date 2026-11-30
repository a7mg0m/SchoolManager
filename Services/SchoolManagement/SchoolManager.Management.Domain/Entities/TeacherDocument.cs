using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    /// <summary>Values are stored and sent to the clients: do not renumber.</summary>
    public enum TeacherDocumentType
    {
        /// <summary>One per teacher; uploading again replaces it</summary>
        NationalId = 1,
        /// <summary>Any number per teacher, each with a title</summary>
        Certificate = 2
    }

    /// <summary>A teacher's national ID or one of their certificates. The file is in private storage, never under wwwroot.</summary>
    public sealed class TeacherDocument : BaseEntity
    {
        public const int MaxTitleLength = 200;

        public Guid TeacherId { get; private set; }
        public TeacherDocumentType Type { get; private set; }

        /// <summary>The certificate's name; null for the national ID</summary>
        public string? Title { get; private set; }

        /// <summary>Name in private storage (a new GUID + extension)</summary>
        public string StoredName { get; private set; } = string.Empty;
        public string ContentType { get; private set; } = string.Empty;
        public long Size { get; private set; }
        public DateTime UploadedOn { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        private TeacherDocument() { }

        public TeacherDocument(Guid teacherId, TeacherDocumentType type, string? title,
            string storedName, string contentType, long size, AuditInfo auditInfo)
        {
            TeacherId = teacherId;
            Type = type;
            Title = title;
            Replace(storedName, contentType, size, auditInfo);
        }

        public void Replace(string storedName, string contentType, long size, AuditInfo auditInfo)
        {
            StoredName = storedName;
            ContentType = contentType;
            Size = size;
            UploadedOn = DateTime.Now;
            AuditInfo = auditInfo;
        }
    }
}
