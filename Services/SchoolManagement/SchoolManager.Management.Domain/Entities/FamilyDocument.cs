using BuildingBlocks;

namespace SchoolManager.Management.Domain
{
    /// <summary>The documents kept for a family. Values are stored and sent to the clients: do not renumber.</summary>
    public enum FamilyDocumentType
    {
        /// <summary>The parent's national ID (owner: the parent)</summary>
        ParentNationalId = 1,
        /// <summary>The student's birth certificate (owner: the student)</summary>
        BirthCertificate = 2,
        /// <summary>The student's personal image (owner: the student)</summary>
        PersonalImage = 3
    }

    /// <summary>
    /// A document of a parent or a student (one of each type per owner; uploading again replaces it).
    /// The file is in private storage, never under wwwroot.
    /// </summary>
    public sealed class FamilyDocument : BaseEntity
    {
        /// <summary>Parent id for ParentNationalId, student id for the other types</summary>
        public Guid OwnerId { get; private set; }
        public FamilyDocumentType Type { get; private set; }

        /// <summary>Name in private storage (a new GUID + extension)</summary>
        public string StoredName { get; private set; } = string.Empty;
        public string ContentType { get; private set; } = string.Empty;
        public long Size { get; private set; }
        public DateTime UploadedOn { get; private set; }

        public AuditInfo AuditInfo { get; private set; } = null!;

        private FamilyDocument() { }

        public FamilyDocument(Guid ownerId, FamilyDocumentType type, string storedName, string contentType, long size, AuditInfo auditInfo)
        {
            OwnerId = ownerId;
            Type = type;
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
