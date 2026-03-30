using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAssessmentApp.Migrations
{
    /// <inheritdoc />
    public partial class AdvisorScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdvisorScore",
                table: "StudentRatings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdvisorScore",
                table: "StudentRatings");
        }
    }
}
