using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManager.ExamsHomework.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExamCommittees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResultApproved",
                table: "Exams",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResultApprovedAt",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResultApprovedBy",
                table: "Exams",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ExamCommittees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommitteeNumber = table.Column<int>(type: "int", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SchoolName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GradeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamCommittees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CommitteeStudents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GradeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeatNumber = table.Column<int>(type: "int", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommitteeStudents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommitteeStudents_ExamCommittees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "ExamCommittees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExamAttendances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CheckInTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    CheckOutTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByType = table.Column<int>(type: "int", nullable: false),
                    RecordedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamAttendances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamAttendances_ExamCommittees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "ExamCommittees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamAttendances_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExamCommitteeProctors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommitteeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProctorType = table.Column<int>(type: "int", nullable: false),
                    ProctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProctorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamCommitteeProctors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamCommitteeProctors_ExamCommittees_CommitteeId",
                        column: x => x.CommitteeId,
                        principalTable: "ExamCommittees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamCommitteeProctors_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommitteeStudents_AcademicYearId_SeatNumber",
                table: "CommitteeStudents",
                columns: new[] { "AcademicYearId", "SeatNumber" },
                unique: true,
                filter: "[SeatNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CommitteeStudents_AcademicYearId_StudentId",
                table: "CommitteeStudents",
                columns: new[] { "AcademicYearId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommitteeStudents_CommitteeId",
                table: "CommitteeStudents",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttendances_CommitteeId",
                table: "ExamAttendances",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttendances_ExamId_StudentId",
                table: "ExamAttendances",
                columns: new[] { "ExamId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeProctors_CommitteeId",
                table: "ExamCommitteeProctors",
                column: "CommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeProctors_ExamId_CommitteeId_ProctorType_ProctorId",
                table: "ExamCommitteeProctors",
                columns: new[] { "ExamId", "CommitteeId", "ProctorType", "ProctorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeProctors_ProctorType_ProctorId",
                table: "ExamCommitteeProctors",
                columns: new[] { "ProctorType", "ProctorId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommittees_AcademicYearId_CommitteeNumber",
                table: "ExamCommittees",
                columns: new[] { "AcademicYearId", "CommitteeNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommitteeStudents");

            migrationBuilder.DropTable(
                name: "ExamAttendances");

            migrationBuilder.DropTable(
                name: "ExamCommitteeProctors");

            migrationBuilder.DropTable(
                name: "ExamCommittees");

            migrationBuilder.DropColumn(
                name: "IsResultApproved",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ResultApprovedAt",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ResultApprovedBy",
                table: "Exams");
        }
    }
}
