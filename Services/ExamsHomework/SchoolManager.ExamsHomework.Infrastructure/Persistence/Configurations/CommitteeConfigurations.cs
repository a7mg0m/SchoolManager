using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.ExamsHomework.Domain;

namespace SchoolManager.ExamsHomework.Infrastructure
{
    public class ExamCommitteeConfiguration : IEntityTypeConfiguration<ExamCommittee>
    {
        public void Configure(EntityTypeBuilder<ExamCommittee> builder)
        {
            builder.ToTable("ExamCommittees");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Location).HasMaxLength(ExamCommittee.MaxLocationLength);
            builder.Property(x => x.SchoolName).IsRequired().HasMaxLength(ExamCommittee.MaxSchoolNameLength);
            builder.HasIndex(x => new { x.AcademicYearId, x.CommitteeNumber }).IsUnique();
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }

    public class CommitteeStudentConfiguration : IEntityTypeConfiguration<CommitteeStudent>
    {
        public void Configure(EntityTypeBuilder<CommitteeStudent> builder)
        {
            builder.ToTable("CommitteeStudents");
            builder.HasKey(x => x.Id);
            builder.HasOne<ExamCommittee>().WithMany().HasForeignKey(x => x.CommitteeId).OnDelete(DeleteBehavior.Cascade);
            // One committee per student and year; a seat number once per year (students without one are allowed)
            builder.HasIndex(x => new { x.AcademicYearId, x.StudentId }).IsUnique();
            builder.HasIndex(x => new { x.AcademicYearId, x.SeatNumber }).IsUnique().HasFilter("[SeatNumber] IS NOT NULL");
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }

    public class ExamCommitteeProctorConfiguration : IEntityTypeConfiguration<ExamCommitteeProctor>
    {
        public void Configure(EntityTypeBuilder<ExamCommitteeProctor> builder)
        {
            builder.ToTable("ExamCommitteeProctors");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.ProctorType).HasConversion<int>();
            builder.Property(x => x.Role).HasConversion<int>();
            builder.Property(x => x.ProctorName).IsRequired().HasMaxLength(ExamCommitteeProctor.MaxNameLength);
            builder.HasOne(x => x.Exam).WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            // A committee with proctors can't be deleted
            builder.HasOne(x => x.Committee).WithMany().HasForeignKey(x => x.CommitteeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.ExamId, x.CommitteeId, x.ProctorType, x.ProctorId }).IsUnique();
            builder.HasIndex(x => new { x.ProctorType, x.ProctorId });
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }

    public class ExamAttendanceConfiguration : IEntityTypeConfiguration<ExamAttendance>
    {
        public void Configure(EntityTypeBuilder<ExamAttendance> builder)
        {
            builder.ToTable("ExamAttendances");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Status).HasConversion<int>();
            builder.Property(x => x.RecordedByType).HasConversion<int>();
            builder.Property(x => x.Notes).HasMaxLength(ExamAttendance.MaxNotesLength);
            builder.HasOne<Exam>().WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne<ExamCommittee>().WithMany().HasForeignKey(x => x.CommitteeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => new { x.ExamId, x.StudentId }).IsUnique();
            builder.HasIndex(x => x.CommitteeId);
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }
}
