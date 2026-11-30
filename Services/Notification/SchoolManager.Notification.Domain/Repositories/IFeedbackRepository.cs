using BuildingBlocks;

namespace SchoolManager.Notification.Domain
{
    public interface IFeedbackRepository : IRepository<Feedback>
    {
        /// <summary>What one parent / teacher / bus sent, newest first (read-only)</summary>
        Task<List<Feedback>> GetForSenderAsync(FeedbackSenderType senderType, Guid senderId, CancellationToken cancellationToken = default);

        /// <summary>Admin list, optionally of one type / status / kind of sender, newest first (read-only)</summary>
        Task<List<Feedback>> SearchReadOnlyAsync(FeedbackType? type, FeedbackStatus? status, FeedbackSenderType? senderType,
            CancellationToken cancellationToken = default);
    }
}
