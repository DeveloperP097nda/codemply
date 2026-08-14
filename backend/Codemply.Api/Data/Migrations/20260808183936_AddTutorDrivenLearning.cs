using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Codemply.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTutorDrivenLearning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsChallenge",
                table: "Tasks",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "Tasks",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TutorFeedback",
                table: "Tasks",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Cheatsheet",
                table: "RoadmapTopics",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TasksGenerated",
                table: "RoadmapTopics",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "BuildGoal",
                table: "Roadmaps",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProjectMode",
                table: "Roadmaps",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProjectPath",
                table: "Roadmaps",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ProjectSummarisedAt",
                table: "Roadmaps",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProjectSummary",
                table: "Roadmaps",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Stage",
                table: "Roadmaps",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "StartingPoint",
                table: "Roadmaps",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Style",
                table: "Roadmaps",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsChallenge",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "TutorFeedback",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Cheatsheet",
                table: "RoadmapTopics");

            migrationBuilder.DropColumn(
                name: "TasksGenerated",
                table: "RoadmapTopics");

            migrationBuilder.DropColumn(
                name: "BuildGoal",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "ProjectMode",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "ProjectPath",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "ProjectSummarisedAt",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "ProjectSummary",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "StartingPoint",
                table: "Roadmaps");

            migrationBuilder.DropColumn(
                name: "Style",
                table: "Roadmaps");
        }
    }
}
