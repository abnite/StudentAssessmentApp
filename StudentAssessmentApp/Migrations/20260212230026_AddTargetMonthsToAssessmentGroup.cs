using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAssessmentApp.Migrations
{
    /// <inheritdoc />
    public partial class AddTargetMonthsToAssessmentGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TargetMonths",
                table: "AssessmentGroups",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetMonths",
                table: "AssessmentGroups");
        }
    }
}
