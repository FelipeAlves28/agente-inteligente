using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingAgent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMeetingContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContextAdditionalNotes",
                table: "Meetings",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ContextEndUtc",
                table: "Meetings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextObservations",
                table: "Meetings",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContextRepresentativeName",
                table: "Meetings",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Meetings",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContextAdditionalNotes",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "ContextEndUtc",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "ContextObservations",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "ContextRepresentativeName",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Meetings");
        }
    }
}
