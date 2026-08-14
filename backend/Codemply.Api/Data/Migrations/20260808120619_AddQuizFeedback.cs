using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuizFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Feedback",
                table: "QuizResults",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Feedback",
                table: "QuizResults");
        }
    }
}
