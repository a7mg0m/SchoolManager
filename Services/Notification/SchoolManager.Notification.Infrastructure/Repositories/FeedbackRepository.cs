using Microsoft.EntityFrameworkCore;
using SchoolManager.Notification.Domain;

namespace SchoolManager.Notification.Infrastructure
{
    public class FeedbackRepository : BaseRepository<Feedback>, IFeedbackRepository
    {
        public FeedbackRepository(NotificationDbContext context) : base(context)
        {
        }

        public async Task<List<Feedback>> GetForSenderAsync(FeedbackSenderType senderType, Guid senderId, CancellationToken cancellationToken = default)
            => await _dbSet.AsNoTracking()
                .Where(f => f.SenderType == senderType && f.SenderId == senderId)
                .OrderByDescending(f => f.AuditInfo.CreatedOn)
                .ToListAsync(cancellationToken);

        public async Task<List<Feedback>> SearchReadOnlyAsync(FeedbackType? type, FeedbackStatus? status, FeedbackSenderType? senderType,
            CancellationToken cancellationToken = default)
            => await _dbSet.AsNoTracking()
                .Where(f => (type == null || f.Type == type) && (status == null || f.Status == status)
                    && (senderType == null || f.SenderType == senderType))
                .OrderByDescending(f => f.AuditInfo.CreatedOn)
                .ToListAsync(cancellationToken);
    }
}
