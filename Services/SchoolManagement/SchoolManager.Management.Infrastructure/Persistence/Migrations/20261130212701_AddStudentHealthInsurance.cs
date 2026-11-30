using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManager.Management.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentHealthInsurance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoKey",
                table: "Students",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Governorate",
                table: "SchoolInfos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Hospital",
                table: "SchoolInfos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InsuranceBranchManager",
                table: "SchoolInfos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrincipalName",
                table: "SchoolInfos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpecialistClinic",
                table: "SchoolInfos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudentHealthInsurances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InsuranceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentHealthInsurances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentHealthInsurances_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentHealthInsuranceYears",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentHealthInsuranceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentHealthInsuranceYears", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentHealthInsuranceYears_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentHealthInsuranceYears_StudentHealthInsurances_StudentHealthInsuranceId",
                        column: x => x.StudentHealthInsuranceId,
                        principalTable: "StudentHealthInsurances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentHealthInsurances_InsuranceNumber",
                table: "StudentHealthInsurances",
                column: "InsuranceNumber",
                unique: true,
                filter: "[InsuranceNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentHealthInsurances_StudentId",
                table: "StudentHealthInsurances",
                column: "StudentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentHealthInsuranceYears_AcademicYearId",
                table: "StudentHealthInsuranceYears",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentHealthInsuranceYears_StudentHealthInsuranceId_AcademicYearId",
                table: "StudentHealthInsuranceYears",
                columns: new[] { "StudentHealthInsuranceId", "AcademicYearId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentHealthInsuranceYears");

            migrationBuilder.DropTable(
                name: "StudentHealthInsurances");

            migrationBuilder.DropColumn(
                name: "PhotoKey",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "Governorate",
                table: "SchoolInfos");

            migrationBuilder.DropColumn(
                name: "Hospital",
                table: "SchoolInfos");

            migrationBuilder.DropColumn(
                name: "InsuranceBranchManager",
                table: "SchoolInfos");

            migrationBuilder.DropColumn(
                name: "PrincipalName",
                table: "SchoolInfos");

            migrationBuilder.DropColumn(
                name: "SpecialistClinic",
                table: "SchoolInfos");
        }
    }
}
