using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRoadmapTopicSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Summary",
                table: "RoadmapTopics",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Summary",
                table: "RoadmapTopics");
        }
    }
}
