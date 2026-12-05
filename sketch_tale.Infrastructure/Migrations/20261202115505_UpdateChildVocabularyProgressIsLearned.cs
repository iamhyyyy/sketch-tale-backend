using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sketch_tale.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateChildVocabularyProgressIsLearned : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CorrectAnswersCount",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "TotalQuizAttempts",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "WrongAnswersCount",
                table: "ChildVocabularyProgresses");

            migrationBuilder.AddColumn<bool>(
                name: "IsLearned",
                table: "ChildVocabularyProgresses",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLearned",
                table: "ChildVocabularyProgresses");

            migrationBuilder.AddColumn<int>(
                name: "CorrectAnswersCount",
                table: "ChildVocabularyProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TotalQuizAttempts",
                table: "ChildVocabularyProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WrongAnswersCount",
                table: "ChildVocabularyProgresses",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }
    }
}
