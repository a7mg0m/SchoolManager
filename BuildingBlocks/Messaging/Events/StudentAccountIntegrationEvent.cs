namespace BuildingBlocks.Messaging.Events
{
    public enum StudentAccountChangeType
    {
        Created = 1,
        Updated = 2,
        Deleted = 3
    }

    /// <summary>
    /// A student's own login (parent app) was created, changed or removed in the Management service.
    /// Published on <see cref="Topics.ManagementStudents"/> with the student id as key. The Identity service keeps the
    /// student's User (role Student, same id as the student) and UserProfile (StudentId + the parent's ParentId) in sync.
    /// For <see cref="StudentAccountChangeType.Deleted"/> only StudentId is meaningful.
    /// </summary>
    public sealed record StudentAccountIntegrationEvent : IntegrationEvent
    {
        public StudentAccountChangeType ChangeType { get; init; }
        public Guid StudentId { get; init; }
        public Guid ParentId { get; init; }
        public string FullNameAr { get; init; } = string.Empty;
        public string FullNameEn { get; init; } = string.Empty;
        public string? LoginName { get; init; }

        /// <summary>BCrypt hash of a new password, or null to keep the current one. Never the plain password.</summary>
        public string? PasswordHash { get; init; }

        /// <summary>False when the student left (graduated / transferred): the login is switched off</summary>
        public bool IsActive { get; init; } = true;
        public Guid ChangedBy { get; init; }
    }
}
