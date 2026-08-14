using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChallengeTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsChallengeTopic",
                table: "RoadmapTopics",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsChallengeTopic",
                table: "RoadmapTopics");
        }
    }
}
