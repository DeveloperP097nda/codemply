using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMultipleApiKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ActiveApiKeyId",
                table: "AspNetUsers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UserApiKeys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EncryptedKey = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    Hint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserApiKeys", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserApiKeys_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserApiKeys_UserId",
                table: "UserApiKeys",
                column: "UserId");

            migrationBuilder.Sql(
                """
                SET QUOTED_IDENTIFIER ON;

                DECLARE @moved TABLE (UserId uniqueidentifier, KeyId uniqueidentifier);

                INSERT INTO [UserApiKeys]
                    ([Id], [UserId], [Provider], [Label], [EncryptedKey], [Hint], [Model], [CreatedAt])
                OUTPUT inserted.[UserId], inserted.[Id] INTO @moved
                SELECT
                    NEWID(),
                    u.[Id],
                    ISNULL(u.[ApiKeyProvider], 'Anthropic'),
                    ISNULL(u.[ApiKeyProvider], 'Anthropic'),
                    u.[EncryptedApiKey],
                    '',
                    u.[ApiKeyModel],
                    SYSDATETIMEOFFSET()
                FROM [AspNetUsers] u
                WHERE u.[EncryptedApiKey] IS NOT NULL AND LEN(u.[EncryptedApiKey]) > 0;

                UPDATE u
                SET u.[ActiveApiKeyId] = m.[KeyId]
                FROM [AspNetUsers] u
                INNER JOIN @moved m ON m.[UserId] = u.[Id];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserApiKeys");

            migrationBuilder.DropColumn(
                name: "ActiveApiKeyId",
                table: "AspNetUsers");
        }
    }
}
