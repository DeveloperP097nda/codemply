using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddApiKeyModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApiKeyModel",
                table: "AspNetUsers",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApiKeyModel",
                table: "AspNetUsers");
        }
    }
}
