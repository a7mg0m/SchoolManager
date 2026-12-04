using BuildingBlocks.Messaging.Events;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    /// <summary>
    /// A student's own login (parent app), entered with the student on the admin parent page.
    /// Checks the login name and password, keeps the name on the student and makes the event that the Identity
    /// service turns into the student's User and UserProfile.
    /// </summary>
    public static class StudentAccount
    {
        public const string LoginNameTooShort = "StudentLoginNameTooShort";
        public const string LoginNameTooLong = "StudentLoginNameTooLong";
        public const string LoginNameExists = "StudentLoginNameExists";
        public const string PasswordRequired = "StudentPasswordRequired";
        public const string PasswordTooShort = "StudentPasswordTooShort";

        /// <summary>
        /// Applies the login entered for <paramref name="student"/>: returns the event to send, or null when nothing changes.
        /// <paramref name="takenInRequest"/>: login names already used in the same save (the parent's and other students').
        /// </summary>
        public static async Task<StudentAccountIntegrationEvent?> ApplyAsync(
            Student student, Parent parent, ParentStudentDto input, ISet<string> takenInRequest,
            IParentRepository parents, IStudentRepository students, Guid changedBy)
        {
            var had = student.LoginName;
            var wanted = input.LoginName?.Trim() ?? string.Empty;

            if (wanted.Length == 0)
            {
                if (had is null) return null;
                student.SetLoginName(null);
                return Deleted(student.Id, changedBy); // the login is removed
            }

            if (wanted.Length < ParentAccount.LoginNameMinLength) throw new ParentAccountException(LoginNameTooShort);
            if (wanted.Length > ParentAccount.LoginNameMaxLength) throw new ParentAccountException(LoginNameTooLong);
            if (!takenInRequest.Add(wanted)
                || (await parents.SearchAsync(p => p.LoginName == wanted)).Any()
                || (await students.SearchAsync(s => s.LoginName == wanted)).Any(s => s.Id != student.Id))
                throw new ParentAccountException(LoginNameExists);

            string? hash = null;
            if (!string.IsNullOrEmpty(input.Password))
            {
                if (input.Password.Length < ParentAccount.PasswordMinLength) throw new ParentAccountException(PasswordTooShort);
                hash = BCrypt.Net.BCrypt.HashPassword(input.Password);
            }
            else if (had is null)
            {
                throw new ParentAccountException(PasswordRequired); // a new login needs a password
            }

            student.SetLoginName(wanted);
            return From(student, parent.Id, had is null ? StudentAccountChangeType.Created : StudentAccountChangeType.Updated, changedBy, hash);
        }

        /// <summary>True when a student already has this login name (parent logins must not take it)</summary>
        public static async Task<bool> UsedByStudentAsync(string loginName, IStudentRepository students)
            => (await students.SearchAsync(s => s.LoginName == loginName)).Any();

        public static StudentAccountIntegrationEvent From(Student student, Guid parentId, StudentAccountChangeType type, Guid changedBy, string? passwordHash = null)
            => new()
            {
                ChangeType = type,
                StudentId = student.Id,
                ParentId = parentId,
                FullNameAr = student.FullName.Arabic,
                FullNameEn = student.FullName.English,
                LoginName = student.LoginName,
                PasswordHash = passwordHash,
                IsActive = student.IsActive,
                ChangedBy = changedBy
            };

        public static StudentAccountIntegrationEvent Deleted(Guid studentId, Guid changedBy)
            => new() { ChangeType = StudentAccountChangeType.Deleted, StudentId = studentId, ChangedBy = changedBy };
    }
}
