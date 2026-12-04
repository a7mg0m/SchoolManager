using BuildingBlocks;
using BuildingBlocks.CQRS;
using BuildingBlocks.Messaging;
using BuildingBlocks.Messaging.Events;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
	public class SyncStudentAccountsCommandHandler(
		IStudentRepository students,
		IParentRepository parents,
		ITeacherRepository teachers,
		IUnitOfWork unitOfWork,
		IIntegrationEventOutbox outbox,
		ICurrentUserService currentUser)
		: ICommandHandler<SyncStudentAccountsCommand, SyncStudentAccountsResult>
	{
		public async Task<SyncStudentAccountsResult> Handle(SyncStudentAccountsCommand command, CancellationToken cancellationToken)
		{
			var allStudents = await students.GetAllAsync();
			var allParents = await parents.GetAllAsync();
			var allTeachers = await teachers.GetAllAsync();

			// Login names already taken (Identity also uses a parent's phone / a teacher's National ID when no login name was entered)
			var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var p in allParents) Add(taken, p.LoginName ?? p.PhoneNumber);
			foreach (var t in allTeachers) Add(taken, t.LoginName ?? t.NationalId);
			foreach (var s in allStudents) Add(taken, s.LoginName);

			int created = 0, updated = 0, skipped = 0;
			foreach (var student in allStudents)
			{
				if (student.LoginName is not null)
				{
					// Identity treats Updated as "create or update" for the profile; the password is kept
					outbox.Enqueue(Topics.ManagementStudents, student.Id.ToString(),
						StudentAccount.From(student, student.ParentId, StudentAccountChangeType.Updated, currentUser.UserId));
					updated++;
					continue;
				}

				var nationalId = student.NationalId?.Trim() ?? string.Empty;
				if (nationalId.Length < ParentAccount.LoginNameMinLength
					|| nationalId.Length > ParentAccount.LoginNameMaxLength
					|| nationalId.Length < ParentAccount.PasswordMinLength
					|| !taken.Add(nationalId))
				{
					skipped++;
					continue;
				}

				student.SetLoginName(nationalId);
				outbox.Enqueue(Topics.ManagementStudents, student.Id.ToString(),
					StudentAccount.From(student, student.ParentId, StudentAccountChangeType.Created, currentUser.UserId,
						BCrypt.Net.BCrypt.HashPassword(nationalId)));
				created++;
			}

			await unitOfWork.SaveChangesAsync();
			return new SyncStudentAccountsResult(created, updated, skipped);
		}

		private static void Add(HashSet<string> set, string? value)
		{
			if (!string.IsNullOrWhiteSpace(value)) set.Add(value.Trim());
		}
	}
}
