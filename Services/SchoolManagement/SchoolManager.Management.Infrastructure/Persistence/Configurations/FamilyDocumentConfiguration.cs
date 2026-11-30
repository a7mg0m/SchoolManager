using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.Management.Domain;

namespace SchoolManager.Management.Infrastructure
{
    public class FamilyDocumentConfiguration : IEntityTypeConfiguration<FamilyDocument>
    {
        public void Configure(EntityTypeBuilder<FamilyDocument> builder)
        {
            builder.ToTable("FamilyDocuments");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.StoredName).IsRequired().HasMaxLength(100);
            builder.Property(x => x.ContentType).IsRequired().HasMaxLength(100);
            builder.HasIndex(x => new { x.OwnerId, x.Type }).IsUnique();
            builder.ConfigureAudit(x => x.AuditInfo);
        }
    }
}
