using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAssessmentApp.Migrations
{
    /// <inheritdoc />
    public partial class AddFinalSelfAssessmentWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FinalReflectionNote",
                table: "StudentRatings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FinalSelfScore",
                table: "StudentRatings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FinalSelfSubmittedAtUtc",
                table: "StudentAssessments",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinalReflectionNote",
                table: "StudentRatings");

            migrationBuilder.DropColumn(
                name: "FinalSelfScore",
                table: "StudentRatings");

            migrationBuilder.DropColumn(
                name: "FinalSelfSubmittedAtUtc",
                table: "StudentAssessments");
        }
    }
}
