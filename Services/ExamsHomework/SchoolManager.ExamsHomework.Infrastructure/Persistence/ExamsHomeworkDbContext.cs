using Microsoft.EntityFrameworkCore;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    public class ExamsHomeworkDbContext : DbContext
    {
        public ExamsHomeworkDbContext(DbContextOptions<ExamsHomeworkDbContext> options) : base(options)
        {
        }

        public DbSet<Exam> Exams => Set<Exam>();
        public DbSet<ExamResult> ExamResults => Set<ExamResult>();
        public DbSet<Homework> Homeworks => Set<Homework>();
        public DbSet<HomeworkPublish> HomeworkPublishes => Set<HomeworkPublish>();
        public DbSet<HomeworkQuestion> HomeworkQuestions => Set<HomeworkQuestion>();
        public DbSet<ExamCommittee> ExamCommittees => Set<ExamCommittee>();
        public DbSet<CommitteeStudent> CommitteeStudents => Set<CommitteeStudent>();
        public DbSet<ExamCommitteeProctor> ExamCommitteeProctors => Set<ExamCommitteeProctor>();
        public DbSet<ExamAttendance> ExamAttendances => Set<ExamAttendance>();

        // Transactional outbox (Kafka): events saved with the business change, published in the background
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ExamsHomeworkDbContext).Assembly);
            base.OnModelCreating(modelBuilder);
        }
    }
}
