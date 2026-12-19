using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingAgent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MeetingReminderFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ReminderSent",
                table: "Meetings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReminderSentAtUtc",
                table: "Meetings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReminderSent",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "ReminderSentAtUtc",
                table: "Meetings");
        }
    }
}
