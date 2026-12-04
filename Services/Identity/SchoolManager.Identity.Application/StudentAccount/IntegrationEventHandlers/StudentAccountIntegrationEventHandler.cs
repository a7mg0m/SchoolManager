using BuildingBlocks;
using BuildingBlocks.Messaging;
using BuildingBlocks.Messaging.Events;
using Microsoft.Extensions.Logging;
using SchoolManager.Identity.Domain;

namespace SchoolManager.Identity.Application
{
    /// <summary>
    /// Keeps a student's own login (parent app) in sync with the Management service ("management.students" topic):
    /// a User with role Student and the student's id, and a UserProfile linked to the student (StudentId) and to
    /// their parent (ParentId), so the token lets the student use the parent features for themself.
    ///
    /// - Created / Updated: create the User + UserProfile if missing, otherwise update them; a student who left is
    ///   switched off (and on again when back).
    /// - Deleted: delete the User and its UserProfile.
    /// Idempotent; problems a retry cannot fix (login name used by another user) are logged and skipped.
    /// </summary>
    public class StudentAccountIntegrationEventHandler : IIntegrationEventHandler<StudentAccountIntegrationEvent>
    {
        private const string PlaceholderEmailDomain = "students.local";

        private readonly IUserRepository _userRepository;
        private readonly IUserProfileRepository _profileRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<StudentAccountIntegrationEventHandler> _logger;

        public StudentAccountIntegrationEventHandler(
            IUserRepository userRepository,
            IUserProfileRepository profileRepository,
            IRoleRepository roleRepository,
            IUnitOfWork unitOfWork,
            ILogger<StudentAccountIntegrationEventHandler> logger)
        {
            _userRepository = userRepository;
            _profileRepository = profileRepository;
            _roleRepository = roleRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task HandleAsync(StudentAccountIntegrationEvent evt, CancellationToken cancellationToken)
        {
            if (evt.StudentId == Guid.Empty)
            {
                _logger.LogWarning("Student account event {EventId} has no student id, skipped", evt.EventId);
                return;
            }

            if (evt.ChangeType == StudentAccountChangeType.Deleted)
                await DeleteAsync(evt);
            else
                await UpsertAsync(evt);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task UpsertAsync(StudentAccountIntegrationEvent evt)
        {
            var now = DateTime.Now;
            var loginName = evt.LoginName?.Trim() ?? string.Empty;
            if (loginName.Length == 0)
            {
                _logger.LogError("Student {StudentId}: no login name, no login created", evt.StudentId);
                return;
            }
            if (await _roleRepository.GetByIdAsync(RoleIds.Student) is null)
                throw new InvalidOperationException("The Student role is missing (seed data)"); // retried, then logged

            var (firstName, lastName) = PersonNames.Split(evt.FullNameEn, evt.FullNameAr);
            var email = $"student-{evt.StudentId:N}@{PlaceholderEmailDomain}";
            var hash = string.IsNullOrWhiteSpace(evt.PasswordHash) ? null : evt.PasswordHash;
            var user = await _userRepository.GetByIdAsync(evt.StudentId);

            if (user is null)
            {
                if (hash is null)
                {
                    _logger.LogError("Student {StudentId}: no password, no login created", evt.StudentId);
                    return;
                }
                if (await LoginNameUsedByOtherAsync(loginName, evt.StudentId))
                {
                    _logger.LogError("Student {StudentId}: no login created, login name {LoginName} is already used", evt.StudentId, loginName);
                    return;
                }
                user = new User(evt.StudentId, loginName, email, hash, evt.IsActive, false, null, RoleIds.Student, new AuditInfo(now, evt.ChangedBy));
                await _userRepository.AddAsync(user);
                _logger.LogInformation("Student {StudentId}: login {LoginName} created", evt.StudentId, loginName);
            }
            else
            {
                var name = user.LoginName;
                if (loginName != user.LoginName)
                {
                    if (await LoginNameUsedByOtherAsync(loginName, user.Id))
                        _logger.LogWarning("Student {StudentId}: login name {LoginName} is used by another user, keeping {Current}",
                            evt.StudentId, loginName, user.LoginName);
                    else
                        name = loginName;
                }
                var audit = user.AuditInfo.Updated(now, evt.ChangedBy);
                user.Update(name, string.IsNullOrEmpty(user.Email) ? email : user.Email, RoleIds.Student, audit);
                if (hash is not null) user.ChangePassword(hash, audit);
                if (evt.IsActive && !user.IsActive) user.Activate(audit);
                if (!evt.IsActive && user.IsActive) user.Deactivate(audit);
            }

            // Profile: names from the student; the image is kept (the student sets it in My Profile)
            var profile = (await _profileRepository.SearchAsync(p => p.UserId == user.Id)).FirstOrDefault();
            if (profile is null)
            {
                profile = new UserProfile(user.Id, firstName, lastName, user.Email, string.Empty, string.Empty,
                    Array.Empty<byte>(), new AuditInfo(now, evt.ChangedBy));
                await _profileRepository.AddAsync(profile);
            }
            else
            {
                profile.Update(firstName, lastName, profile.Email, profile.PhoneNumber, profile.Address, profile.ProfileImage,
                    profile.AuditInfo.Updated(now, evt.ChangedBy));
            }

            // Token: student_id (themself) + parent_id (the parent features, limited to the student)
            profile.LinkStudent(evt.StudentId);
            profile.LinkParent(evt.ParentId);
        }

        private async Task DeleteAsync(StudentAccountIntegrationEvent evt)
        {
            var user = await _userRepository.GetByIdAsync(evt.StudentId);
            if (user is null) return;
            if (user.IsReserved)
            {
                _logger.LogWarning("Student {StudentId}: user is reserved and was not deleted", evt.StudentId);
                return;
            }
            foreach (var profile in await _profileRepository.SearchAsync(p => p.UserId == user.Id))
                _profileRepository.Remove(profile);
            _userRepository.Remove(user);
            _logger.LogInformation("Student {StudentId}: login {LoginName} deleted", evt.StudentId, user.LoginName);
        }

        private async Task<bool> LoginNameUsedByOtherAsync(string loginName, Guid userId)
            => (await _userRepository.SearchAsync(u => u.LoginName == loginName)).Any(u => u.Id != userId);
    }
}
