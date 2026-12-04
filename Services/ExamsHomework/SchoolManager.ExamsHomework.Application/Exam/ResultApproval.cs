using BuildingBlocks;
using BuildingBlocks.CQRS;
using BuildingBlocks.Messaging;
using BuildingBlocks.Messaging.Events;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Application
{
    /// <summary>The "result saved" notification of one student (Notification service, through Kafka)</summary>
    public static class ExamResultEvents
    {
        public static void Enqueue(IIntegrationEventOutbox outbox, Exam exam, Guid studentId, double score, bool isCorrection, Guid savedBy) =>
            outbox.Enqueue(Topics.ExamsExamResultSaved, exam.Id.ToString(), new ExamResultSavedIntegrationEvent
            {
                ExamId = exam.Id,
                ExamType = (int)exam.ExamType,
                SubjectId = exam.SubjectId,
                GradeId = exam.GradeId,
                SectionId = exam.SectionId,
                AcademicYearId = exam.AcademicYearId,
                ExamDate = exam.ExamDate,
                StudentId = studentId,
                Score = score,
                Weight = exam.Weight,
                SuccessScore = exam.SuccessScore,
                IsCorrection = isCorrection,
                SavedBy = savedBy
            });
    }

    /// <summary>
    /// Approves a Midterm / Final / Second final result: parents see it from now on and are notified (as a correction
    /// when it had been approved before). False when there is no such exam.
    /// </summary>
    public record ApproveExamResultCommand(Guid ExamId) : ICommand<bool>;

    public class ApproveExamResultCommandHandler(
        ICurrentUserService currentUser,
        IExamRepository exams,
        IExamResultRepository results,
        IIntegrationEventOutbox outbox,
        IUnitOfWork unitOfWork) : ICommandHandler<ApproveExamResultCommand, bool>
    {
        public async Task<bool> Handle(ApproveExamResultCommand command, CancellationToken cancellationToken)
        {
            var exam = await exams.GetByIdAsync(command.ExamId);
            if (exam is null) return false;

            var approvedBefore = exam.ResultApprovedAt is not null;
            exam.ApproveResult(currentUser.UserId, DateTime.Now);
            foreach (var result in (await results.SearchAsync(r => r.ExamId == exam.Id)).GroupBy(r => r.StudentId).Select(g => g.First()))
                ExamResultEvents.Enqueue(outbox, exam, result.StudentId, result.Score, approvedBefore, currentUser.UserId);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    /// <summary>Withdraws the approval: hidden from parents again, and scores can be changed. False when there is no such exam.</summary>
    public record UnapproveExamResultCommand(Guid ExamId) : ICommand<bool>;

    public class UnapproveExamResultCommandHandler(IExamRepository exams, IUnitOfWork unitOfWork) : ICommandHandler<UnapproveExamResultCommand, bool>
    {
        public async Task<bool> Handle(UnapproveExamResultCommand command, CancellationToken cancellationToken)
        {
            var exam = await exams.GetByIdAsync(command.ExamId);
            if (exam is null) return false;
            exam.UnapproveResult();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
