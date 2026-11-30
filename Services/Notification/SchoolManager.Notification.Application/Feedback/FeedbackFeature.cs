using BuildingBlocks;
using BuildingBlocks.CQRS;
using Microsoft.Extensions.Logging;
using SchoolManager.Notification.Domain;

namespace SchoolManager.Notification.Application
{
    // ---------------------------------------------------------------------------------------------------------------
    // DTOs
    // ---------------------------------------------------------------------------------------------------------------

    public class FeedbackDto
    {
        public Guid Id { get; set; }
        public FeedbackType Type { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public FeedbackSenderType SenderType { get; set; }
        public Guid SenderId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public Guid? StudentId { get; set; }
        public string? StudentName { get; set; }
        public FeedbackStatus Status { get; set; }
        public string? Reply { get; set; }
        public DateTime? RepliedAt { get; set; }
        public DateTime CreatedOn { get; set; }

        public static FeedbackDto From(Domain.Feedback f) => new()
        {
            Id = f.Id,
            Type = f.Type,
            Subject = f.Subject,
            Message = f.Message,
            SenderType = f.SenderType,
            SenderId = f.SenderId,
            SenderName = f.SenderName,
            StudentId = f.StudentId,
            StudentName = f.StudentName,
            Status = f.Status,
            Reply = f.Reply,
            RepliedAt = f.RepliedAt,
            CreatedOn = f.AuditInfo.CreatedOn
        };
    }

    /// <summary>Body of POST api/feedback/my</summary>
    public class SubmitFeedbackDto
    {
        public FeedbackType Type { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        /// <summary>The sender's name as the app shows it</summary>
        public string? SenderName { get; set; }
        /// <summary>Parent app: the child it is about (optional)</summary>
        public Guid? StudentId { get; set; }
        public string? StudentName { get; set; }
        public Guid? AcademicYearId { get; set; }
    }

    /// <summary>Body of PUT api/feedback/reply/{id}</summary>
    public class ReplyFeedbackDto
    {
        public string? Reply { get; set; }
        public FeedbackStatus Status { get; set; }
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Commands / queries
    // ---------------------------------------------------------------------------------------------------------------

    public record SubmitFeedbackCommand(SubmitFeedbackDto Input, FeedbackSenderType SenderType, Guid SenderId, Guid SenderUserId) : ICommand<FeedbackDto>;
    public record GetMyFeedbackQuery(FeedbackSenderType SenderType, Guid SenderId) : IQuery<List<FeedbackDto>>;
    public record GetAllFeedbackQuery(FeedbackType? Type, FeedbackStatus? Status, FeedbackSenderType? SenderType) : IQuery<List<FeedbackDto>>;
    public record ReplyFeedbackCommand(Guid Id, string? Reply, FeedbackStatus Status) : ICommand<FeedbackDto?>;
    public record DeleteFeedbackCommand(Guid Id) : ICommand<bool>;

    public class SubmitFeedbackCommandHandler(IFeedbackRepository feedback, IUnitOfWork unitOfWork) : ICommandHandler<SubmitFeedbackCommand, FeedbackDto>
    {
        public async Task<FeedbackDto> Handle(SubmitFeedbackCommand command, CancellationToken cancellationToken)
        {
            var i = command.Input;
            var entity = new Domain.Feedback(i.Type, i.Subject, i.Message, command.SenderType, command.SenderId, command.SenderUserId,
                i.SenderName ?? string.Empty, command.SenderType == FeedbackSenderType.Parent ? i.StudentId : null, i.StudentName,
                i.AcademicYearId, new AuditInfo(DateTime.Now, command.SenderUserId));
            await feedback.AddAsync(entity);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return FeedbackDto.From(entity);
        }
    }

    public class GetMyFeedbackQueryHandler(IFeedbackRepository feedback) : IQueryHandler<GetMyFeedbackQuery, List<FeedbackDto>>
    {
        public async Task<List<FeedbackDto>> Handle(GetMyFeedbackQuery query, CancellationToken cancellationToken)
            => (await feedback.GetForSenderAsync(query.SenderType, query.SenderId, cancellationToken)).Select(FeedbackDto.From).ToList();
    }

    public class GetAllFeedbackQueryHandler(IFeedbackRepository feedback) : IQueryHandler<GetAllFeedbackQuery, List<FeedbackDto>>
    {
        public async Task<List<FeedbackDto>> Handle(GetAllFeedbackQuery query, CancellationToken cancellationToken)
            => (await feedback.SearchReadOnlyAsync(query.Type, query.Status, query.SenderType, cancellationToken)).Select(FeedbackDto.From).ToList();
    }

    /// <summary>
    /// The school answers: saves the reply / status and, when there is a new reply, notifies the sender (their app's
    /// notifications and a push): the teacher, the bus's driver, or the parents of the child it was about.
    /// </summary>
    public class ReplyFeedbackCommandHandler(
        IFeedbackRepository feedback,
        INotificationRepository notifications,
        INotificationPushService push,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        ILogger<ReplyFeedbackCommandHandler> logger) : ICommandHandler<ReplyFeedbackCommand, FeedbackDto?>
    {
        public async Task<FeedbackDto?> Handle(ReplyFeedbackCommand command, CancellationToken cancellationToken)
        {
            var entity = await feedback.GetByIdAsync(command.Id);
            if (entity is null) return null;

            var replied = entity.Answer(command.Reply, command.Status, currentUser.UserId);
            await feedback.UpdateAsync(entity);

            Domain.Notification? notice = null;
            if (replied && Target(entity) is var (teacherId, busId, studentId) && (teacherId ?? busId ?? studentId) is not null)
            {
                var kind = entity.Type == FeedbackType.Complaint ? "شكواك" : "اقتراحك";
                var now = DateTime.Now;
                notice = new Domain.Notification(
                    $"رد المدرسة على {kind}: {entity.Subject}",
                    entity.Reply!,
                    DateOnly.FromDateTime(now),
                    NotificationTypeEnum.Message,
                    DefaultImages.Notification,
                    new AuditInfo(now, currentUser.UserId),
                    entity.AcademicYearId);
                notice.AddTarget(null, null, teacherId, studentId, new AuditInfo(now, currentUser.UserId), busId);
                notice.MarkSystem(NotificationSource.Feedback, Guid.NewGuid());
                await notifications.AddAsync(notice);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);

            if (notice is not null)
            {
                await push.PushNotificationAsync(notice, cancellationToken);
                if (notice.PushSentAt is not null) await unitOfWork.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Feedback {FeedbackId}: reply notification sent", entity.Id);
            }
            return FeedbackDto.From(entity);
        }

        /// <summary>Who gets the reply: the teacher, the bus (its driver), or the child's parents (no child: nobody)</summary>
        private static (Guid? TeacherId, Guid? BusId, Guid? StudentId) Target(Domain.Feedback f) => f.SenderType switch
        {
            FeedbackSenderType.Teacher => (f.SenderId, null, null),
            FeedbackSenderType.Driver => (null, f.SenderId, null),
            _ => (null, null, f.StudentId)
        };
    }

    public class DeleteFeedbackCommandHandler(IFeedbackRepository feedback, IUnitOfWork unitOfWork) : ICommandHandler<DeleteFeedbackCommand, bool>
    {
        public async Task<bool> Handle(DeleteFeedbackCommand command, CancellationToken cancellationToken)
        {
            var entity = await feedback.GetByIdAsync(command.Id);
            if (entity is null) return false;
            feedback.Remove(entity);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
