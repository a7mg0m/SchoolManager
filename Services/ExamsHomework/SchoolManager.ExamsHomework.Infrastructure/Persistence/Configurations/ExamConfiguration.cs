using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    public class ExamConfiguration : IEntityTypeConfiguration<Exam>
    {
        public void Configure(EntityTypeBuilder<Exam> builder)
        {
            builder.ToTable("Exams");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.ExamType).HasConversion<int>();
            builder.Property(x => x.AnswerModelUrl).HasMaxLength(500);
            builder.ConfigureAudit(x => x.AuditInfo);

            // The exams of a year / of a grade in a year (apps, admin lists, reports)
            builder.HasIndex(x => new { x.AcademicYearId, x.GradeId, x.SectionId });
        }
    }
}
