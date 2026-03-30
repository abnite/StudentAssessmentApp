using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentAssessmentApp.Migrations
{
    /// <inheritdoc />
    public partial class AddInterimAddition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AdvisorFeedbacks_StudentAssessmentId",
                table: "AdvisorFeedbacks");

            migrationBuilder.AddColumn<int>(
                name: "InterimAdvisorScore",
                table: "StudentRatings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FinalSentAtUtc",
                table: "StudentAssessments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "InterimReviewedAtUtc",
                table: "StudentAssessments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "InterimSentAtUtc",
                table: "StudentAssessments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Stage",
                table: "AdvisorFeedbacks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "StudentProgressNotes",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    StudentAssessmentId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SkillId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DateAdded = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AddedById = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: true),
                    DateDeleted = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedById = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Token = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentProgressNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentProgressNotes_AspNetUsers_AddedById",
                        column: x => x.AddedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentProgressNotes_AspNetUsers_DeletedById",
                        column: x => x.DeletedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentProgressNotes_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_StudentProgressNotes_StudentAssessments_StudentAssessmentId",
                        column: x => x.StudentAssessmentId,
                        principalTable: "StudentAssessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorFeedbacks_StudentAssessmentId",
                table: "AdvisorFeedbacks",
                column: "StudentAssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProgressNotes_AddedById",
                table: "StudentProgressNotes",
                column: "AddedById");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProgressNotes_DeletedById",
                table: "StudentProgressNotes",
                column: "DeletedById");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProgressNotes_SkillId",
                table: "StudentProgressNotes",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProgressNotes_StudentAssessmentId",
                table: "StudentProgressNotes",
                column: "StudentAssessmentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentProgressNotes");

            migrationBuilder.DropIndex(
                name: "IX_AdvisorFeedbacks_StudentAssessmentId",
                table: "AdvisorFeedbacks");

            migrationBuilder.DropColumn(
                name: "InterimAdvisorScore",
                table: "StudentRatings");

            migrationBuilder.DropColumn(
                name: "FinalSentAtUtc",
                table: "StudentAssessments");

            migrationBuilder.DropColumn(
                name: "InterimReviewedAtUtc",
                table: "StudentAssessments");

            migrationBuilder.DropColumn(
                name: "InterimSentAtUtc",
                table: "StudentAssessments");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "AdvisorFeedbacks");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorFeedbacks_StudentAssessmentId",
                table: "AdvisorFeedbacks",
                column: "StudentAssessmentId",
                unique: true);
        }
    }
}
