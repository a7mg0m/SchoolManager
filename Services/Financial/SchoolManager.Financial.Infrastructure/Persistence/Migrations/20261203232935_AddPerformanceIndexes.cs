using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManager.Financial.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StudentFees_AcademicYearId",
                table: "StudentFees",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentFees_StudentId_AcademicYearId",
                table: "StudentFees",
                columns: new[] { "StudentId", "AcademicYearId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentFees_AcademicYearId",
                table: "StudentFees");

            migrationBuilder.DropIndex(
                name: "IX_StudentFees_StudentId_AcademicYearId",
                table: "StudentFees");
        }
    }
}
