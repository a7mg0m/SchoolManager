using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class TeacherDocumentConfiguration : IEntityTypeConfiguration<TeacherDocument>
    {
        public void Configure(EntityTypeBuilder<TeacherDocument> builder)
        {
            builder.ToTable("TeacherDocuments");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Title).HasMaxLength(TeacherDocument.MaxTitleLength);
            builder.Property(x => x.StoredName).IsRequired().HasMaxLength(100);
            builder.Property(x => x.ContentType).IsRequired().HasMaxLength(100);

            builder.HasIndex(x => x.TeacherId, "IX_TeacherDocuments_TeacherId");
            // One national ID per teacher (certificates are not limited by this index)
            builder.HasIndex(x => x.TeacherId, "IX_TeacherDocuments_TeacherId_NationalId").IsUnique().HasFilter("[Type] = 1");
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }
}
