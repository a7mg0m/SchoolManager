using BuildingBlocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManager.Financial.Domain;

namespace SchoolManager.Financial.Infrastructure
{
    public class StudentFeeConfiguration : IEntityTypeConfiguration<StudentFee>
    {
        public void Configure(EntityTypeBuilder<StudentFee> builder)
        {
            builder.ToTable("StudentFees");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.StudentId).IsRequired();
            builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
            builder.Property(x => x.DueDate).IsRequired();
            builder.Property(x => x.WaivedAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.WaiveReason).HasMaxLength(StudentFee.MaxWaiveReasonLength);

            // A student's fees (of a year), and the fees of a year (lists, reports)
            builder.HasIndex(x => new { x.StudentId, x.AcademicYearId });
            builder.HasIndex(x => x.AcademicYearId);

            // Bus fee: one student fee per bus assignment (the Kafka handler relies on it to stay idempotent)
            builder.HasIndex(x => x.BusAssignmentId).IsUnique().HasFilter("[BusAssignmentId] IS NOT NULL");

            // The fees it was made of (loaded with the student fee)
            builder.OwnsMany(x => x.Items, item =>
            {
                item.ToTable("StudentFeeItems");
                item.WithOwner().HasForeignKey("StudentFeeId");
                item.Property<int>("Id");
                item.HasKey("Id");
                item.Property(i => i.FeeId).IsRequired();
                item.Property(i => i.Amount).HasColumnType("decimal(18,2)");
                item.HasIndex(i => i.FeeId);
            });
            builder.Navigation(x => x.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.Ignore(x => x.NetAmount);
            builder.Ignore(x => x.Balance);

            ConfigureMoney(builder, x => x.TotalAmount, "TotalAmount", "TotalCurrency");
            ConfigureMoney(builder, x => x.DiscountAmount, "DiscountAmount", "DiscountCurrency");
            ConfigureMoney(builder, x => x.PaidAmount, "PaidAmount", "PaidCurrency");
        }

        private static void ConfigureMoney(EntityTypeBuilder<StudentFee> builder,
            System.Linq.Expressions.Expression<Func<StudentFee, Money?>> navigation, string amountColumn, string currencyColumn)
        {
            builder.OwnsOne(navigation, money =>
            {
                money.Property(m => m.Amount).HasColumnName(amountColumn).HasColumnType("decimal(18,2)").IsRequired();
                money.Property(m => m.Currency).HasColumnName(currencyColumn).HasMaxLength(10).IsRequired();
            });
            builder.Navigation(navigation).IsRequired();
        }
    }
}
