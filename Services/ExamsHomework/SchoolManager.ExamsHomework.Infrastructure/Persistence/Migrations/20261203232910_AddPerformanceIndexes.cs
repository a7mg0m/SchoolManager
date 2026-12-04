using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManager.ExamsHomework.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Exams_AcademicYearId_GradeId_SectionId",
                table: "Exams",
                columns: new[] { "AcademicYearId", "GradeId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamResults_StudentId",
                table: "ExamResults",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Exams_AcademicYearId_GradeId_SectionId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_ExamResults_StudentId",
                table: "ExamResults");
        }
    }
}
