using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManager.Notification.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_AcademicYearId",
                table: "Notifications");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_AcademicYearId_SentOn",
                table: "Notifications",
                columns: new[] { "AcademicYearId", "SentOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_AcademicYearId_SentOn",
                table: "Notifications");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_AcademicYearId",
                table: "Notifications",
                column: "AcademicYearId");
        }
    }
}
