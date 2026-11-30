using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.Notification.Domain;

namespace SchoolManager.Notification.Infrastructure
{
    public class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
    {
        public void Configure(EntityTypeBuilder<Feedback> builder)
        {
            builder.ToTable("Feedbacks");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();

            builder.Property(x => x.Type).HasConversion<int>();
            builder.Property(x => x.Status).HasConversion<int>();
            builder.Property(x => x.SenderType).HasConversion<int>();
            builder.Property(x => x.Subject).HasMaxLength(Feedback.MaxSubjectLength).IsRequired();
            builder.Property(x => x.Message).HasMaxLength(Feedback.MaxMessageLength).IsRequired();
            builder.Property(x => x.Reply).HasMaxLength(Feedback.MaxReplyLength);
            builder.Property(x => x.SenderName).HasMaxLength(Feedback.MaxNameLength);
            builder.Property(x => x.StudentName).HasMaxLength(Feedback.MaxNameLength);

            // The app's own list, and the admin list by status
            builder.HasIndex(x => new { x.SenderType, x.SenderId });
            builder.HasIndex(x => x.Status);

            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }
}
