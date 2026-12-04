namespace SchoolManager.Notification.Application
{
    /// <summary>
    /// Someone the logged-in user may chat with (from the Management service): for a teacher the parents of their
    /// students, for a parent the teachers of their children. The user id equals the teacher / parent id.
    /// </summary>
    /// <param name="DetailAr">Children ("ولي أمر سارة") or subjects ("رياضيات، علوم")</param>
    /// <param name="IsStudent">
    /// For a teacher: one of their students (the user id is the student id). Names the student's chats; offered as a
    /// new contact only when <paramref name="HasLogin"/>.
    /// </param>
    /// <param name="HasLogin">A student with their own login (parent app), who can receive messages</param>
    public sealed record ChatContact(Guid UserId, string NameAr, string NameEn, string DetailAr, string DetailEn,
        bool IsStudent = false, bool HasLogin = true)
    {
        /// <summary>Can be chosen for a new chat: a parent / teacher, or a student with a login</summary>
        public bool CanStartChat => !IsStudent || HasLogin;
    }
}
