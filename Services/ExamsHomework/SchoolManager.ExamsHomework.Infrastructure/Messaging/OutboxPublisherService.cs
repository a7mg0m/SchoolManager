using BuildingBlocks.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    /// <summary>
    /// Every few seconds, sends pending outbox messages to Kafka (oldest first) and marks them as processed.
    /// When Kafka is unreachable the batch stops at the failed message, so the order is kept,
    /// and it is retried on the next run.
    /// Once an hour, messages sent more than a week ago are deleted (in small batches), so the table stays small.
    /// </summary>
    public class OutboxPublisherService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
        private const int BatchSize = 50;

        /// <summary>Sent messages are kept this long (to look into a problem), then deleted</summary>
        private static readonly TimeSpan KeepSent = TimeSpan.FromDays(7);
        private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);
        private const int CleanupBatchSize = 5000;
        private DateTime _nextCleanup = DateTime.MinValue;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IEventPublisher _publisher;
        private readonly ILogger<OutboxPublisherService> _logger;

        public OutboxPublisherService(IServiceScopeFactory scopeFactory, IEventPublisher publisher, ILogger<OutboxPublisherService> logger)
        {
            _scopeFactory = scopeFactory;
            _publisher = publisher;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
                    await PublishPendingAsync(stoppingToken);
                    if (DateTime.UtcNow >= _nextCleanup)
                    {
                        _nextCleanup = DateTime.UtcNow + CleanupInterval;
                        await DeleteOldSentAsync(stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // e.g. database not reachable: try again on the next tick
                    _logger.LogError(ex, "Outbox publishing failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        /// <summary>Deletes messages sent before the keep period, a batch at a time (short locks); pending ones are never touched</summary>
        private async Task DeleteOldSentAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ExamsHomeworkDbContext>();
            var cutoff = DateTime.UtcNow - KeepSent;
            var total = 0;
            int deleted;
            do
            {
                var batch = context.OutboxMessages
                    .Where(m => m.ProcessedOn != null && m.ProcessedOn < cutoff)
                    .OrderBy(m => m.ProcessedOn)
                    .Select(m => m.Id)
                    .Take(CleanupBatchSize);
                deleted = await context.OutboxMessages.Where(m => batch.Contains(m.Id)).ExecuteDeleteAsync(stoppingToken);
                total += deleted;
            }
            while (deleted == CleanupBatchSize && !stoppingToken.IsCancellationRequested);

            if (total > 0)
                _logger.LogInformation("Outbox: deleted {Count} messages sent before {Cutoff:u}", total, cutoff);
        }

        private async Task PublishPendingAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ExamsHomeworkDbContext>();

            var pending = await context.OutboxMessages
                .Where(m => m.ProcessedOn == null)
                .OrderBy(m => m.OccurredOn)
                .Take(BatchSize)
                .ToListAsync(stoppingToken);

            if (pending.Count == 0)
                return;

            foreach (var message in pending)
            {
                try
                {
                    await _publisher.PublishAsync(message.Topic, message.Key, message.Payload, message.EventType, stoppingToken);
                    message.ProcessedOn = DateTime.UtcNow;
                    message.LastError = null;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    message.Attempts++;
                    message.LastError = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                    _logger.LogWarning("Publishing outbox message {Id} ({EventType}) failed (attempt {Attempts}): {Error}",
                        message.Id, message.EventType, message.Attempts, ex.Message);
                    break; // keep the order: later messages wait for this one
                }
            }

            await context.SaveChangesAsync(stoppingToken);
        }
    }
}
