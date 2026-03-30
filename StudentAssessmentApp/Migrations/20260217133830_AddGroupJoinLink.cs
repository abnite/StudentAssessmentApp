using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAssessmentApp.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupJoinLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GroupJoinToken",
                table: "AssessmentGroups",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "JoinLinkEnabled",
                table: "AssessmentGroups",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "JoinLinkExpiresAtUtc",
                table: "AssessmentGroups",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GroupJoinToken",
                table: "AssessmentGroups");

            migrationBuilder.DropColumn(
                name: "JoinLinkEnabled",
                table: "AssessmentGroups");

            migrationBuilder.DropColumn(
                name: "JoinLinkExpiresAtUtc",
                table: "AssessmentGroups");
        }
    }
}
