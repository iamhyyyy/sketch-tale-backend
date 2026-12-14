using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sketch_tale.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updateDBForCustomStory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CharacterSlotTemplates_StoryPageTemplates_StoryPageId",
                table: "CharacterSlotTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_StoryQuizTemplates_StoryTemplates_StoryTemplateId",
                table: "StoryQuizTemplates");

            migrationBuilder.RenameColumn(
                name: "StoryPageId",
                table: "CharacterSlotTemplates",
                newName: "StoryPageTemplateId");

            migrationBuilder.RenameIndex(
                name: "IX_CharacterSlotTemplates_StoryPageId",
                table: "CharacterSlotTemplates",
                newName: "IX_CharacterSlotTemplates_StoryPageTemplateId");

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryRoleTemplateId",
                table: "UserStoryCharacterMappings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "StoryRoleCustomId",
                table: "UserStoryCharacterMappings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryTemplateId",
                table: "StoryQuizTemplates",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "StoryPageTemplateId",
                table: "StoryQuizTemplates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<string>(
                name: "RawText",
                table: "StoryPageTemplates",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "BackgroundUrl",
                table: "StoryPageTemplates",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "ChoicePromptAudioUrl",
                table: "StoryPageTemplates",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChoicePromptText",
                table: "StoryPageTemplates",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEndingPage",
                table: "StoryPageTemplates",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStartPage",
                table: "StoryPageTemplates",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DecisionTimeSeconds",
                table: "ReadingLogs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "StoryPageChoiceTemplateId",
                table: "ReadingLogs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryTemplateId",
                table: "GeneratedStories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "LastPageCustomId",
                table: "GeneratedStories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LastPageTemplateId",
                table: "GeneratedStories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceType",
                table: "GeneratedStories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "StoryCustomId",
                table: "GeneratedStories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnlockedEndingPageIdsJson",
                table: "GeneratedStories",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StoryCustoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EducationThemeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    AgeGroup = table.Column<int>(type: "integer", nullable: false),
                    CoverImageUrl = table.Column<string>(type: "text", nullable: false),
                    TotalPageNumbers = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoryCustoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoryCustoms_EducationThemes_EducationThemeId",
                        column: x => x.EducationThemeId,
                        principalTable: "EducationThemes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StoryPageChoiceTemplate",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourcePageId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetPageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChoiceText = table.Column<string>(type: "text", nullable: false),
                    ChoiceAudioUrl = table.Column<string>(type: "text", nullable: true),
                    ChoiceIconUrl = table.Column<string>(type: "text", nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    RequiredCanFly = table.Column<bool>(type: "boolean", nullable: false),
                    RequiredCanSwim = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoryPageChoiceTemplate", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoryPageChoiceTemplate_StoryPageTemplates_SourcePageId",
                        column: x => x.SourcePageId,
                        principalTable: "StoryPageTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StoryPageChoiceTemplate_StoryPageTemplates_TargetPageId",
                        column: x => x.TargetPageId,
                        principalTable: "StoryPageTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StoryPageCustoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryCustomId = table.Column<Guid>(type: "uuid", nullable: false),
                    PageNumber = table.Column<int>(type: "integer", nullable: false),
                    RawText = table.Column<string>(type: "text", nullable: true),
                    BackgroundUrl = table.Column<string>(type: "text", nullable: true),
                    AudioNarrationUrl = table.Column<string>(type: "text", nullable: true),
                    CompositionJson = table.Column<string>(type: "text", nullable: true),
                    IsStartPage = table.Column<bool>(type: "boolean", nullable: false),
                    IsEndingPage = table.Column<bool>(type: "boolean", nullable: false),
                    ChoicePromptText = table.Column<string>(type: "text", nullable: true),
                    ChoicePromptAudioUrl = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoryPageCustoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoryPageCustoms_StoryCustoms_StoryCustomId",
                        column: x => x.StoryCustomId,
                        principalTable: "StoryCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StoryRoleCustoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryCustomId = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryRoleType = table.Column<int>(type: "integer", nullable: false),
                    RoleName = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    AllowCustomCharacter = table.Column<bool>(type: "boolean", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    CanFly = table.Column<bool>(type: "boolean", nullable: false),
                    CanSwim = table.Column<bool>(type: "boolean", nullable: false),
                    RequiresParentApproval = table.Column<bool>(type: "boolean", nullable: false),
                    DefaultAssetUrl = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoryRoleCustoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoryRoleCustoms_StoryCustoms_StoryCustomId",
                        column: x => x.StoryCustomId,
                        principalTable: "StoryCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StoryPageChoiceCustom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourcePageId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetPageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChoiceText = table.Column<string>(type: "text", nullable: false),
                    ChoiceAudioUrl = table.Column<string>(type: "text", nullable: true),
                    ChoiceIconUrl = table.Column<string>(type: "text", nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    RequiredCanFly = table.Column<bool>(type: "boolean", nullable: false),
                    RequiredCanSwim = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoryPageChoiceCustom", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoryPageChoiceCustom_StoryPageCustoms_SourcePageId",
                        column: x => x.SourcePageId,
                        principalTable: "StoryPageCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StoryPageChoiceCustom_StoryPageCustoms_TargetPageId",
                        column: x => x.TargetPageId,
                        principalTable: "StoryPageCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StoryQuizCustoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryPageCustomId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionText = table.Column<string>(type: "text", nullable: false),
                    QuestionAudioUrl = table.Column<string>(type: "text", nullable: true),
                    QuestionPicUrl = table.Column<string>(type: "text", nullable: true),
                    OptionsJson = table.Column<string>(type: "text", nullable: false),
                    CorrectOptionIndex = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StoryCustomId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoryQuizCustoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoryQuizCustoms_StoryCustoms_StoryCustomId",
                        column: x => x.StoryCustomId,
                        principalTable: "StoryCustoms",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StoryQuizCustoms_StoryPageCustoms_StoryPageCustomId",
                        column: x => x.StoryPageCustomId,
                        principalTable: "StoryPageCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyCustoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryPageCustomId = table.Column<Guid>(type: "uuid", nullable: false),
                    WordVi = table.Column<string>(type: "text", nullable: false),
                    WordEn = table.Column<string>(type: "text", nullable: false),
                    Meaning = table.Column<string>(type: "text", nullable: false),
                    IPA = table.Column<string>(type: "text", nullable: false),
                    AudioUrlVi = table.Column<string>(type: "text", nullable: false),
                    AudioUrlEn = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyCustoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularyCustoms_StoryPageCustoms_StoryPageCustomId",
                        column: x => x.StoryPageCustomId,
                        principalTable: "StoryPageCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CharacterSlotCustoms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryPageCustomId = table.Column<Guid>(type: "uuid", nullable: false),
                    StoryRoleCustomId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosX = table.Column<float>(type: "real", nullable: false),
                    PosY = table.Column<float>(type: "real", nullable: false),
                    Scale = table.Column<float>(type: "real", nullable: false),
                    FlipHorizontal = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreateBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdateBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CharacterSlotCustoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CharacterSlotCustoms_StoryPageCustoms_StoryPageCustomId",
                        column: x => x.StoryPageCustomId,
                        principalTable: "StoryPageCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CharacterSlotCustoms_StoryRoleCustoms_StoryRoleCustomId",
                        column: x => x.StoryRoleCustomId,
                        principalTable: "StoryRoleCustoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserStoryCharacterMappings_StoryRoleCustomId",
                table: "UserStoryCharacterMappings",
                column: "StoryRoleCustomId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserStoryCharacterMapping_ExclusiveRole",
                table: "UserStoryCharacterMappings",
                sql: "(\"StoryRoleTemplateId\" IS NOT NULL AND \"StoryRoleCustomId\" IS NULL)\r\nOR\r\n(\"StoryRoleTemplateId\" IS NULL AND \"StoryRoleCustomId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_StoryQuizTemplates_StoryPageTemplateId",
                table: "StoryQuizTemplates",
                column: "StoryPageTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedStories_LastPageCustomId",
                table: "GeneratedStories",
                column: "LastPageCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedStories_LastPageTemplateId",
                table: "GeneratedStories",
                column: "LastPageTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedStories_StoryCustomId",
                table: "GeneratedStories",
                column: "StoryCustomId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GeneratedStory_ExclusiveSource",
                table: "GeneratedStories",
                sql: "(\"SourceType\" = 1 AND \"StoryTemplateId\" IS NOT NULL AND \"StoryCustomId\" IS NULL AND \"LastPageCustomId\" IS NULL)\r\nOR\r\n(\"SourceType\" = 2 AND \"StoryCustomId\" IS NOT NULL AND \"StoryTemplateId\" IS NULL AND \"LastPageTemplateId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_CharacterSlotCustoms_StoryPageCustomId",
                table: "CharacterSlotCustoms",
                column: "StoryPageCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_CharacterSlotCustoms_StoryRoleCustomId",
                table: "CharacterSlotCustoms",
                column: "StoryRoleCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryCustoms_EducationThemeId",
                table: "StoryCustoms",
                column: "EducationThemeId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryPageChoiceCustom_SourcePageId",
                table: "StoryPageChoiceCustom",
                column: "SourcePageId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryPageChoiceCustom_TargetPageId",
                table: "StoryPageChoiceCustom",
                column: "TargetPageId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryPageChoiceTemplate_SourcePageId",
                table: "StoryPageChoiceTemplate",
                column: "SourcePageId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryPageChoiceTemplate_TargetPageId",
                table: "StoryPageChoiceTemplate",
                column: "TargetPageId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryPageCustoms_StoryCustomId",
                table: "StoryPageCustoms",
                column: "StoryCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryQuizCustoms_StoryCustomId",
                table: "StoryQuizCustoms",
                column: "StoryCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryQuizCustoms_StoryPageCustomId",
                table: "StoryQuizCustoms",
                column: "StoryPageCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_StoryRoleCustoms_StoryCustomId",
                table: "StoryRoleCustoms",
                column: "StoryCustomId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyCustoms_StoryPageCustomId",
                table: "VocabularyCustoms",
                column: "StoryPageCustomId");

            migrationBuilder.AddForeignKey(
                name: "FK_CharacterSlotTemplates_StoryPageTemplates_StoryPageTemplate~",
                table: "CharacterSlotTemplates",
                column: "StoryPageTemplateId",
                principalTable: "StoryPageTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GeneratedStories_StoryCustoms_StoryCustomId",
                table: "GeneratedStories",
                column: "StoryCustomId",
                principalTable: "StoryCustoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GeneratedStories_StoryPageCustoms_LastPageCustomId",
                table: "GeneratedStories",
                column: "LastPageCustomId",
                principalTable: "StoryPageCustoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_GeneratedStories_StoryPageTemplates_LastPageTemplateId",
                table: "GeneratedStories",
                column: "LastPageTemplateId",
                principalTable: "StoryPageTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_StoryQuizTemplates_StoryPageTemplates_StoryPageTemplateId",
                table: "StoryQuizTemplates",
                column: "StoryPageTemplateId",
                principalTable: "StoryPageTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StoryQuizTemplates_StoryTemplates_StoryTemplateId",
                table: "StoryQuizTemplates",
                column: "StoryTemplateId",
                principalTable: "StoryTemplates",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserStoryCharacterMappings_StoryRoleCustoms_StoryRoleCustom~",
                table: "UserStoryCharacterMappings",
                column: "StoryRoleCustomId",
                principalTable: "StoryRoleCustoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CharacterSlotTemplates_StoryPageTemplates_StoryPageTemplate~",
                table: "CharacterSlotTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_GeneratedStories_StoryCustoms_StoryCustomId",
                table: "GeneratedStories");

            migrationBuilder.DropForeignKey(
                name: "FK_GeneratedStories_StoryPageCustoms_LastPageCustomId",
                table: "GeneratedStories");

            migrationBuilder.DropForeignKey(
                name: "FK_GeneratedStories_StoryPageTemplates_LastPageTemplateId",
                table: "GeneratedStories");

            migrationBuilder.DropForeignKey(
                name: "FK_StoryQuizTemplates_StoryPageTemplates_StoryPageTemplateId",
                table: "StoryQuizTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_StoryQuizTemplates_StoryTemplates_StoryTemplateId",
                table: "StoryQuizTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_UserStoryCharacterMappings_StoryRoleCustoms_StoryRoleCustom~",
                table: "UserStoryCharacterMappings");

            migrationBuilder.DropTable(
                name: "CharacterSlotCustoms");

            migrationBuilder.DropTable(
                name: "StoryPageChoiceCustom");

            migrationBuilder.DropTable(
                name: "StoryPageChoiceTemplate");

            migrationBuilder.DropTable(
                name: "StoryQuizCustoms");

            migrationBuilder.DropTable(
                name: "VocabularyCustoms");

            migrationBuilder.DropTable(
                name: "StoryRoleCustoms");

            migrationBuilder.DropTable(
                name: "StoryPageCustoms");

            migrationBuilder.DropTable(
                name: "StoryCustoms");

            migrationBuilder.DropIndex(
                name: "IX_UserStoryCharacterMappings_StoryRoleCustomId",
                table: "UserStoryCharacterMappings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserStoryCharacterMapping_ExclusiveRole",
                table: "UserStoryCharacterMappings");

            migrationBuilder.DropIndex(
                name: "IX_StoryQuizTemplates_StoryPageTemplateId",
                table: "StoryQuizTemplates");

            migrationBuilder.DropIndex(
                name: "IX_GeneratedStories_LastPageCustomId",
                table: "GeneratedStories");

            migrationBuilder.DropIndex(
                name: "IX_GeneratedStories_LastPageTemplateId",
                table: "GeneratedStories");

            migrationBuilder.DropIndex(
                name: "IX_GeneratedStories_StoryCustomId",
                table: "GeneratedStories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GeneratedStory_ExclusiveSource",
                table: "GeneratedStories");

            migrationBuilder.DropColumn(
                name: "StoryRoleCustomId",
                table: "UserStoryCharacterMappings");

            migrationBuilder.DropColumn(
                name: "StoryPageTemplateId",
                table: "StoryQuizTemplates");

            migrationBuilder.DropColumn(
                name: "ChoicePromptAudioUrl",
                table: "StoryPageTemplates");

            migrationBuilder.DropColumn(
                name: "ChoicePromptText",
                table: "StoryPageTemplates");

            migrationBuilder.DropColumn(
                name: "IsEndingPage",
                table: "StoryPageTemplates");

            migrationBuilder.DropColumn(
                name: "IsStartPage",
                table: "StoryPageTemplates");

            migrationBuilder.DropColumn(
                name: "DecisionTimeSeconds",
                table: "ReadingLogs");

            migrationBuilder.DropColumn(
                name: "StoryPageChoiceTemplateId",
                table: "ReadingLogs");

            migrationBuilder.DropColumn(
                name: "LastPageCustomId",
                table: "GeneratedStories");

            migrationBuilder.DropColumn(
                name: "LastPageTemplateId",
                table: "GeneratedStories");

            migrationBuilder.DropColumn(
                name: "SourceType",
                table: "GeneratedStories");

            migrationBuilder.DropColumn(
                name: "StoryCustomId",
                table: "GeneratedStories");

            migrationBuilder.DropColumn(
                name: "UnlockedEndingPageIdsJson",
                table: "GeneratedStories");

            migrationBuilder.RenameColumn(
                name: "StoryPageTemplateId",
                table: "CharacterSlotTemplates",
                newName: "StoryPageId");

            migrationBuilder.RenameIndex(
                name: "IX_CharacterSlotTemplates_StoryPageTemplateId",
                table: "CharacterSlotTemplates",
                newName: "IX_CharacterSlotTemplates_StoryPageId");

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryRoleTemplateId",
                table: "UserStoryCharacterMappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryTemplateId",
                table: "StoryQuizTemplates",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RawText",
                table: "StoryPageTemplates",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BackgroundUrl",
                table: "StoryPageTemplates",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StoryTemplateId",
                table: "GeneratedStories",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CharacterSlotTemplates_StoryPageTemplates_StoryPageId",
                table: "CharacterSlotTemplates",
                column: "StoryPageId",
                principalTable: "StoryPageTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StoryQuizTemplates_StoryTemplates_StoryTemplateId",
                table: "StoryQuizTemplates",
                column: "StoryTemplateId",
                principalTable: "StoryTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
