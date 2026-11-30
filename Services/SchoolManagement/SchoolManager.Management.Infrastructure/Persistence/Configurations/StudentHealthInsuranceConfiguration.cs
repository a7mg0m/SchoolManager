using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class StudentHealthInsuranceConfiguration : IEntityTypeConfiguration<StudentHealthInsurance>
    {
        public void Configure(EntityTypeBuilder<StudentHealthInsurance> builder)
        {
            builder.ToTable("StudentHealthInsurances");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.InsuranceNumber).HasMaxLength(StudentHealthInsurance.MaxInsuranceNumberLength);
            builder.HasIndex(x => x.StudentId).IsUnique();
            // Unique when there is one; any number of students can have none
            builder.HasIndex(x => x.InsuranceNumber).IsUnique().HasFilter("[InsuranceNumber] IS NOT NULL");

            // Deleted with the student, so it never blocks deleting one
            builder.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            builder.HasMany(x => x.Years).WithOne().HasForeignKey(y => y.StudentHealthInsuranceId).OnDelete(DeleteBehavior.Cascade);
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }
}
