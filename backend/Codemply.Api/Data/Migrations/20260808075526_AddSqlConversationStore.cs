using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSqlConversationStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConversationTurns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoadmapTopicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationTurns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LearnerMemoryEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RollingSummary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastUpdated = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearnerMemoryEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationTurns_UserId_RoadmapTopicId_Sequence",
                table: "ConversationTurns",
                columns: new[] { "UserId", "RoadmapTopicId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearnerMemoryEntries_UserId_RoadmapId",
                table: "LearnerMemoryEntries",
                columns: new[] { "UserId", "RoadmapId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConversationTurns");

            migrationBuilder.DropTable(
                name: "LearnerMemoryEntries");
        }
    }
}
