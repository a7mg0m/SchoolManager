using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class StudentHealthInsuranceYearConfiguration : IEntityTypeConfiguration<StudentHealthInsuranceYear>
    {
        public void Configure(EntityTypeBuilder<StudentHealthInsuranceYear> builder)
        {
            builder.ToTable("StudentHealthInsuranceYears");
            builder.HasKey(x => x.Id);
            // Ids are set in code: without this, EF would update a year added to a saved card instead of inserting it
            builder.Property(x => x.Id).ValueGeneratedNever();

            builder.HasIndex(x => new { x.StudentHealthInsuranceId, x.AcademicYearId }).IsUnique();
            builder.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
