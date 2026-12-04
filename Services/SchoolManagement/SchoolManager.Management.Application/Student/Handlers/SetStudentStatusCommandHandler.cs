using BuildingBlocks;
using BuildingBlocks.CQRS;
using BuildingBlocks.Messaging;
using BuildingBlocks.Messaging.Events;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Application
{
    public class SetStudentStatusCommandHandler(ICurrentUserService currentUser, IStudentRepository students, IUnitOfWork unitOfWork, IIntegrationEventOutbox outbox)
        : ICommandHandler<SetStudentStatusCommand, bool>
    {
        public async Task<bool> Handle(SetStudentStatusCommand command, CancellationToken cancellationToken)
        {
            var student = await students.GetByIdAsync(command.Id);
            if (student is null) return false;

            student.ChangeStatus(command.Status, command.Date, command.Note, new AuditInfo(DateTime.Now, currentUser.UserId));
            if (student.LoginName is not null)
                outbox.Enqueue(Topics.ManagementStudents, student.Id.ToString(),
                    StudentAccount.From(student, student.ParentId, StudentAccountChangeType.Updated, currentUser.UserId));
            await unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
