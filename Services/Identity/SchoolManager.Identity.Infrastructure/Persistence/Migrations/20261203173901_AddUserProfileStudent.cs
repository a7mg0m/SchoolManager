using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManager.Identity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserProfileStudent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserProfiles_ParentId",
                table: "UserProfiles");

            migrationBuilder.AddColumn<Guid>(
                name: "StudentId",
                table: "UserProfiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_ParentId",
                table: "UserProfiles",
                column: "ParentId",
                unique: true,
                filter: "[ParentId] IS NOT NULL AND [StudentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_StudentId",
                table: "UserProfiles",
                column: "StudentId",
                unique: true,
                filter: "[StudentId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserProfiles_ParentId",
                table: "UserProfiles");

            migrationBuilder.DropIndex(
                name: "IX_UserProfiles_StudentId",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "UserProfiles");

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_ParentId",
                table: "UserProfiles",
                column: "ParentId",
                unique: true,
                filter: "[ParentId] IS NOT NULL");
        }
    }
}
