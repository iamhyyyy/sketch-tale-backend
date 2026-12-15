using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sketch_tale.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updateDBForChildLearning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChildQuizAnswers_ChildProfiles_ChildProfileId",
                table: "ChildQuizAnswers");

            migrationBuilder.DropIndex(
                name: "IX_ChildVocabularyProgresses_ChildProfileId",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId",
                table: "ChildQuizAnswers");

            migrationBuilder.AlterColumn<Guid>(
                name: "VocabularyTemplateId",
                table: "ChildVocabularyProgresses",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "VocabularyCustomId",
                table: "ChildVocabularyProgresses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryQuizTemplateId",
                table: "ChildQuizAnswers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "ReadingLogId1",
                table: "ChildQuizAnswers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StoryQuizCustomId",
                table: "ChildQuizAnswers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChildVocabularyProgresses_ChildProfileId_VocabularyCustomId",
                table: "ChildVocabularyProgresses",
                columns: new[] { "ChildProfileId", "VocabularyCustomId" },
                unique: true,
                filter: "\"VocabularyCustomId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChildVocabularyProgresses_ChildProfileId_VocabularyTemplate~",
                table: "ChildVocabularyProgresses",
                columns: new[] { "ChildProfileId", "VocabularyTemplateId" },
                unique: true,
                filter: "\"VocabularyTemplateId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChildVocabularyProgresses_VocabularyCustomId",
                table: "ChildVocabularyProgresses",
                column: "VocabularyCustomId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChildVocabularyProgress_ExclusiveVocabulary",
                table: "ChildVocabularyProgresses",
                sql: "(\"VocabularyTemplateId\" IS NOT NULL AND \"VocabularyCustomId\" IS NULL)\r\nOR\r\n(\"VocabularyTemplateId\" IS NULL AND \"VocabularyCustomId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId_StoryQuizCustomId",
                table: "ChildQuizAnswers",
                columns: new[] { "ReadingLogId", "StoryQuizCustomId" },
                unique: true,
                filter: "\"StoryQuizCustomId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId_StoryQuizTemplateId",
                table: "ChildQuizAnswers",
                columns: new[] { "ReadingLogId", "StoryQuizTemplateId" },
                unique: true,
                filter: "\"StoryQuizTemplateId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId1",
                table: "ChildQuizAnswers",
                column: "ReadingLogId1");

            migrationBuilder.CreateIndex(
                name: "IX_ChildQuizAnswers_StoryQuizCustomId",
                table: "ChildQuizAnswers",
                column: "StoryQuizCustomId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChildQuizAnswer_ExclusiveQuiz",
                table: "ChildQuizAnswers",
                sql: "(\"StoryQuizTemplateId\" IS NOT NULL AND \"StoryQuizCustomId\" IS NULL)\r\nOR\r\n(\"StoryQuizTemplateId\" IS NULL AND \"StoryQuizCustomId\" IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_ChildQuizAnswers_ChildProfiles_ChildProfileId",
                table: "ChildQuizAnswers",
                column: "ChildProfileId",
                principalTable: "ChildProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ChildQuizAnswers_ReadingLogs_ReadingLogId1",
                table: "ChildQuizAnswers",
                column: "ReadingLogId1",
                principalTable: "ReadingLogs",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ChildQuizAnswers_StoryQuizCustoms_StoryQuizCustomId",
                table: "ChildQuizAnswers",
                column: "StoryQuizCustomId",
                principalTable: "StoryQuizCustoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ChildVocabularyProgresses_VocabularyCustoms_VocabularyCusto~",
                table: "ChildVocabularyProgresses",
                column: "VocabularyCustomId",
                principalTable: "VocabularyCustoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChildQuizAnswers_ChildProfiles_ChildProfileId",
                table: "ChildQuizAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_ChildQuizAnswers_ReadingLogs_ReadingLogId1",
                table: "ChildQuizAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_ChildQuizAnswers_StoryQuizCustoms_StoryQuizCustomId",
                table: "ChildQuizAnswers");

            migrationBuilder.DropForeignKey(
                name: "FK_ChildVocabularyProgresses_VocabularyCustoms_VocabularyCusto~",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropIndex(
                name: "IX_ChildVocabularyProgresses_ChildProfileId_VocabularyCustomId",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropIndex(
                name: "IX_ChildVocabularyProgresses_ChildProfileId_VocabularyTemplate~",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropIndex(
                name: "IX_ChildVocabularyProgresses_VocabularyCustomId",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChildVocabularyProgress_ExclusiveVocabulary",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId_StoryQuizCustomId",
                table: "ChildQuizAnswers");

            migrationBuilder.DropIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId_StoryQuizTemplateId",
                table: "ChildQuizAnswers");

            migrationBuilder.DropIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId1",
                table: "ChildQuizAnswers");

            migrationBuilder.DropIndex(
                name: "IX_ChildQuizAnswers_StoryQuizCustomId",
                table: "ChildQuizAnswers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChildQuizAnswer_ExclusiveQuiz",
                table: "ChildQuizAnswers");

            migrationBuilder.DropColumn(
                name: "VocabularyCustomId",
                table: "ChildVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "ReadingLogId1",
                table: "ChildQuizAnswers");

            migrationBuilder.DropColumn(
                name: "StoryQuizCustomId",
                table: "ChildQuizAnswers");

            migrationBuilder.AlterColumn<Guid>(
                name: "VocabularyTemplateId",
                table: "ChildVocabularyProgresses",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryQuizTemplateId",
                table: "ChildQuizAnswers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChildVocabularyProgresses_ChildProfileId",
                table: "ChildVocabularyProgresses",
                column: "ChildProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ChildQuizAnswers_ReadingLogId",
                table: "ChildQuizAnswers",
                column: "ReadingLogId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChildQuizAnswers_ChildProfiles_ChildProfileId",
                table: "ChildQuizAnswers",
                column: "ChildProfileId",
                principalTable: "ChildProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
