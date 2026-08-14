using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLearningTaskOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_RoadmapTopicId",
                table: "Tasks");

            migrationBuilder.AddColumn<int>(
                name: "OrderIndex",
                table: "Tasks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_RoadmapTopicId_OrderIndex",
                table: "Tasks",
                columns: new[] { "RoadmapTopicId", "OrderIndex" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_RoadmapTopicId_OrderIndex",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "OrderIndex",
                table: "Tasks");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_RoadmapTopicId",
                table: "Tasks",
                column: "RoadmapTopicId");
        }
    }
}
