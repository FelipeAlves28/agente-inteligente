using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetingAgent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Backfill das mensagens existentes com um valor válido do enum (RF36).
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "Messages",
                type: "TEXT",
                maxLength: 30,
                nullable: false,
                defaultValue: "AgentReply");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Messages");
        }
    }
}
